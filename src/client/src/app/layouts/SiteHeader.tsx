import { useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, NavLink, useLocation } from 'react-router';

import { LanguageSwitch } from '@/components/common/LanguageSwitch';
import { Logo } from '@/components/common/Logo';
import { useLocalizedPath } from '@/hooks/useLanguage';
import { cn } from '@/lib/cn';
import { useUiStore } from '@/stores/ui.store';

/** Logo, nav, language switch; a hamburger under 1024 px that opens the same links as a stacked list. */
export function SiteHeader() {
  const { t } = useTranslation();
  const localized = useLocalizedPath();
  const location = useLocation();
  const { mobileMenuOpen, toggleMobileMenu, closeMobileMenu } = useUiStore();

  useEffect(() => {
    closeMobileMenu();
  }, [location.pathname, closeMobileMenu]);

  const links = [
    { to: localized('gallery'), label: t('nav.gallery') },
    { to: localized('packages'), label: t('nav.packages') },
    { to: localized('about'), label: t('nav.about') },
    { to: localized('faq'), label: t('nav.faq') },
  ];

  return (
    <header className="container-content relative flex flex-wrap items-center justify-between gap-4 py-4 sm:py-7">
      <Link to={localized()} aria-label={t('nav.home')} className="flex items-center">
        <Logo alt={t('meta.siteName')} size="header" className="hidden sm:block" />
        <Logo alt={t('meta.siteName')} size="mobile" className="sm:hidden" />
      </Link>

      <nav aria-label={t('nav.menu')} className="hidden items-center gap-7 lg:flex">
        {links.map((link) => (
          <NavLink
            key={link.to}
            to={link.to}
            className={({ isActive }) => cn('nav-link', isActive && 'text-accent')}
          >
            {link.label}
          </NavLink>
        ))}
        <NavLink to={localized('booking')} className="nav-link text-accent">
          {t('nav.booking')}
        </NavLink>
      </nav>

      <div className="flex items-center gap-3">
        <LanguageSwitch className="hidden lg:inline-flex" />
        <button
          type="button"
          onClick={toggleMobileMenu}
          aria-expanded={mobileMenuOpen}
          aria-controls="mobile-menu"
          aria-label={mobileMenuOpen ? t('nav.closeMenu') : t('nav.menu')}
          className="flex size-11 flex-col items-center justify-center gap-[5px] rounded-full border border-ink lg:hidden"
        >
          <span aria-hidden="true" className="block h-0.5 w-[18px] rounded bg-ink" />
          <span aria-hidden="true" className="block h-0.5 w-[18px] rounded bg-ink" />
        </button>
      </div>

      {mobileMenuOpen && (
        <nav
          id="mobile-menu"
          aria-label={t('nav.menu')}
          className="flex basis-full flex-col gap-2 rounded-[28px] rounded-ee-[70px] bg-surface p-6 lg:hidden"
        >
          {[...links, { to: localized('booking'), label: t('nav.booking') }].map((link) => (
            <NavLink
              key={link.to}
              to={link.to}
              className={({ isActive }) =>
                cn('nav-link flex min-h-[44px] items-center text-[22px]', isActive && 'text-accent')
              }
            >
              {link.label}
            </NavLink>
          ))}
          <LanguageSwitch className="mt-3 self-start" />
        </nav>
      )}
    </header>
  );
}
