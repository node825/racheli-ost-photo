import { zodResolver } from '@hookform/resolvers/zod';
import { useMemo } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';

import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { fieldAria, FormField } from '@/components/ui/form-field';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { useLogin } from '@/hooks/useAuth';
import { useCountdown } from '@/hooks/useCountdown';
import { isApiError } from '@/lib/api-error';
import { formatCountdown } from '@/lib/format';
import {
  emptyLoginForm,
  isLoginField,
  type LoginFormValues,
  loginSchema,
} from '@/schemas/login.schema';

type Failure =
  | { kind: 'none' }
  | { kind: 'fields' }
  | { kind: 'credentials' }
  | { kind: 'locked'; endsAt: number }
  | { kind: 'general'; code: string };

/** Reads one failed attempt. The lockout end is fixed here, once per error, so the countdown has a target. */
function classifyFailure(error: unknown): Failure {
  if (!error) {
    return { kind: 'none' };
  }

  if (!isApiError(error)) {
    return { kind: 'general', code: 'unknown' };
  }

  if (error.isValidation) {
    return { kind: 'fields' };
  }

  if (error.isUnauthorized) {
    return { kind: 'credentials' };
  }

  if (error.isLocked && error.retryAfterSeconds !== null) {
    return { kind: 'locked', endsAt: Date.now() + error.retryAfterSeconds * 1000 };
  }

  return { kind: 'general', code: error.errorCode };
}

/**
 * Email, password, remember-me and the sign-in button, with every failure of the login request shown
 * inline: field errors on their fields, a wrong password under the password, a lockout as a countdown that
 * keeps the button disabled, anything else as the generic text for its error code.
 */
export function LoginForm() {
  const { t } = useTranslation();
  const login = useLogin();
  const failure = useMemo(() => classifyFailure(login.error), [login.error]);
  const remaining = useCountdown(failure.kind === 'locked' ? failure.endsAt : null);
  const locked = failure.kind === 'locked' && remaining > 0;

  const { register, handleSubmit, setError, control, formState } = useForm<LoginFormValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: emptyLoginForm,
  });

  const errorText = (field: keyof LoginFormValues) => {
    const code = formState.errors[field]?.message;
    return code ? t(`errors.${code}`, { defaultValue: t('errors.validation.invalid') }) : undefined;
  };

  async function onSubmit(values: LoginFormValues) {
    try {
      await login.mutateAsync({
        credentials: { email: values.email, password: values.password },
        rememberMe: values.rememberMe,
      });
      // Success fills the auth store; LoginPage redirects as soon as it sees the active session.
    } catch (error) {
      if (isApiError(error) && error.isValidation) {
        // Server field errors land on the same fields the client validates.
        for (const [field, codes] of Object.entries(error.fieldErrors)) {
          if (isLoginField(field) && codes[0]) {
            setError(field, { type: 'server', message: codes[0] });
          }
        }
      }
      // Everything else is read from login.error and rendered below.
    }
  }

  // A wrong password marks the password field itself, as in the reference; the lockout and the generic
  // failures stand on their own line in the same place.
  const passwordError =
    errorText('password') ??
    (failure.kind === 'credentials' ? t('errors.auth.invalid_credentials') : undefined);

  const formError = locked
    ? t('admin.login.lockedFor', { time: formatCountdown(remaining) })
    : failure.kind === 'general'
      ? t(`errors.${failure.code}`, { defaultValue: t('errors.unknown') })
      : undefined;

  return (
    <form
      onSubmit={(event) => void handleSubmit(onSubmit)(event)}
      noValidate
      className="flex flex-col gap-3.5"
    >
      <FormField id="email" label={t('admin.login.email')} error={errorText('email')}>
        <Input
          {...register('email')}
          {...fieldAria('email', errorText('email'))}
          type="email"
          inputMode="email"
          dir="ltr"
          autoComplete="username"
        />
      </FormField>

      <FormField id="password" label={t('admin.login.password')} error={passwordError}>
        <Input
          {...register('password')}
          {...fieldAria('password', passwordError)}
          type="password"
          dir="ltr"
          autoComplete="current-password"
        />
      </FormField>

      {formError && (
        <p role="alert" className="m-0 text-sm font-semibold text-accent">
          {formError}
        </p>
      )}

      <div className="flex min-h-11 items-center gap-2">
        <Controller
          control={control}
          name="rememberMe"
          render={({ field }) => (
            <Checkbox
              id="rememberMe"
              checked={field.value}
              onCheckedChange={(checked) => field.onChange(checked === true)}
              onBlur={field.onBlur}
            />
          )}
        />
        <Label htmlFor="rememberMe" className="cursor-pointer text-[15px] font-light">
          {t('admin.login.rememberMe')}
        </Label>
      </div>

      <Button
        type="submit"
        variant="primary"
        disabled={login.isPending || locked}
        className="mt-1.5"
      >
        {login.isPending ? t('admin.login.submitting') : t('admin.login.submit')}
      </Button>
    </form>
  );
}
