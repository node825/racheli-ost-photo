import { z } from 'zod';

// Every message is an i18n key under `errors`; the server's LoginValidator uses the same keys, so a field
// error from either side renders the same text next to the same field.
export const loginSchema = z.object({
  email: z
    .string()
    .trim()
    .min(1, 'auth.email.required')
    .email('auth.email.invalid')
    .max(200, 'auth.email.too_long'),
  password: z.string().min(1, 'auth.password.required'),
  // A plain boolean rather than `.default(false)`: a schema default gives the form different input and
  // output types, which zodResolver and useForm<LoginFormValues> cannot share. emptyLoginForm holds the default.
  rememberMe: z.boolean(),
});

export type LoginFormValues = z.infer<typeof loginSchema>;

export const emptyLoginForm: LoginFormValues = {
  email: '',
  password: '',
  rememberMe: false,
};

/** True for the field names the server may report errors on; anything else has no place in the form. */
export function isLoginField(field: string): field is keyof LoginFormValues {
  return field in emptyLoginForm;
}
