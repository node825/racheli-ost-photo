import { useTranslation } from 'react-i18next';
import { Navigate, useLocation, useSearchParams } from 'react-router';

import { LoginBackground } from '@/components/common/Backgrounds';
import { DancingHeading } from '@/components/common/DancingHeading';
import { Eyebrow } from '@/components/common/Eyebrow';
import { Logo } from '@/components/common/Logo';
import { useAuth } from '@/hooks/useAuth';
import { usePageTitle } from '@/hooks/usePageTitle';
import { LOGIN_REDIRECT, type LoginRedirectState } from '@/lib/auth-redirect';

import { LoginForm } from './LoginForm';

/** Where a signed-in admin lands when the redirect carried no target. */
const ADMIN_HOME = '/admin';

/**
 * Screen 8 (docs/design/screens/08-admin-login.html): the sign-in card on the ground background.
 * The admin display language is a saved preference applied by the admin shell, so this
 * page only reads translations and never switches the language itself.
 */
export function LoginPage() {
  const { t } = useTranslation();
  const { isAuthenticated } = useAuth();
  const location = useLocation();
  const [searchParams] = useSearchParams();
  usePageTitle(t('admin.login.pageTitle'));

  // One declarative redirect covers both cases: a session that was active on arrival, and the one the
  // form has just opened. Navigating from the form as well would race with this one.
  if (isAuthenticated) {
    const state = location.state as LoginRedirectState | null;
    return <Navigate replace to={state?.from ?? ADMIN_HOME} />;
  }

  const sessionExpired =
    searchParams.get(LOGIN_REDIRECT.reasonParam) === LOGIN_REDIRECT.reasons.sessionExpired;

  return (
    <main className="relative flex min-h-dvh items-center justify-center overflow-hidden bg-ground px-6 py-12 text-ink">
      <LoginBackground />
      <div className="relative flex w-full max-w-[440px] flex-col gap-[22px] rounded-[28px] rounded-ee-[90px] bg-surface p-7 sm:p-10">
        <Logo size="login" alt={t('meta.siteName')} className="mx-auto" />

        <div className="flex flex-col gap-1 text-center">
          <Eyebrow className="text-[13px]">{t('admin.login.eyebrow')}</Eyebrow>
          <DancingHeading
            text={t('admin.login.title')}
            letterColors={['plum']}
            className="font-display text-[40px] leading-[1.05] font-medium text-balance"
          />
        </div>

        {sessionExpired && (
          <p role="status" className="m-0 rounded-input bg-butter/60 px-4 py-3 text-center text-sm">
            {t('admin.auth.sessionExpired')}
          </p>
        )}

        <LoginForm />

        <p className="m-0 text-center text-[13px] font-light text-ink-muted">
          {t('admin.login.footer')}
        </p>
      </div>
    </main>
  );
}
