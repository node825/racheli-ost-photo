import { useEffect } from 'react';
import { Outlet } from 'react-router';

import { Toaster } from '@/components/ui/toaster';
import { useAdminLanguage } from '@/hooks/useAdminLanguage';
import { applyLanguage } from '@/i18n';

/**
 * Layout route of the whole `/admin` tree, login screen included. Admin URLs carry no language segment,
 * so the saved preference plays the part the `/:lang` segment plays for the public site: it
 * switches i18next and sets `lang` and `dir` on <html>. The pages below are not remounted: `useTranslation`
 * re-renders them and every admin query key carries the language, and a remount while a suspense query is
 * still pending sent React into an endless re-suspend loop.
 *
 * The toast host sits here, outside the outlet, so a toast raised while signing out is still shown once
 * the login screen has replaced the shell.
 */
export function AdminRoot() {
  const { language } = useAdminLanguage();

  useEffect(() => {
    void applyLanguage(language);
  }, [language]);

  return (
    <>
      <Outlet />
      <Toaster />
    </>
  );
}
