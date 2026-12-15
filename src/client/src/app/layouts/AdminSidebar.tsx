import { useTranslation } from 'react-i18next';
import { Link, NavLink } from 'react-router';

import { Eyebrow } from '@/components/common/Eyebrow';
import { Logo } from '@/components/common/Logo';
import { toast } from '@/components/ui/toaster';
import { useAdminLanguage } from '@/hooks/useAdminLanguage';
import { useLogout } from '@/hooks/useAuth';
import { useDashboardBadge } from '@/hooks/useDashboard';
import { healthVerdict, useHealth } from '@/hooks/useHealth';
import { cn } from '@/lib/cn';
import { HEALTH_CHECKS } from '@/services/health.service';

const ADMIN_HOME = '/admin';

/** 14 px radius pills, 44 px tall; the active one is the single accent colour of the shell. */
const navLinkClassName =
  'flex min-h-[44px] items-center justify-between gap-3 rounded-[14px] px-3.5 py-3 text-base transition-colors';

/**
 * The admin sidebar: white logo, nav with the "new requests" badge, and a footer with the link to the
 * public site, the language switch, the system status and sign-out. The footer links are lilac on ink as
 * in the reference (6.4:1, AA). Every action is at least 44 px tall.
 */
export function AdminSidebar() {
  const { t } = useTranslation();
  const { language, toggle } = useAdminLanguage();
  const newRequests = useDashboardBadge();
  const logout = useLogout();

  const links = [
    { to: ADMIN_HOME, label: t('admin.nav.dashboard'), end: true },
    { to: '/admin/photos', label: t('admin.nav.photos') },
    { to: '/admin/catalog', label: t('admin.nav.catalog') },
    { to: '/admin/bookings', label: t('admin.nav.bookings'), badge: newRequests },
    { to: '/admin/content', label: t('admin.nav.content') },
  ];

  async function signOut() {
    // mutateAsync resolves after useLogout has cleared the session and started the navigation; the toast
    // host lives in AdminRoot and outlives this sidebar, so the message shows on the login screen.
    await logout.mutateAsync();
    toast(t('admin.auth.loggedOut'));
  }

  return (
    <aside className="flex w-full shrink-0 flex-col gap-2 bg-ink px-5 py-6 text-ground lg:sticky lg:top-0 lg:h-dvh lg:w-[240px] lg:overflow-y-auto">
      <Logo variant="light" size="footer" alt={t('meta.siteName')} className="self-start" />
      <Eyebrow className="px-3 pb-2 text-[12px] text-lilac">{t('admin.nav.section')}</Eyebrow>

      <nav aria-label={t('admin.nav.section')} className="flex flex-col gap-2">
        {links.map((link) => (
          <NavLink
            key={link.to}
            to={link.to}
            end={link.end}
            className={({ isActive }) =>
              cn(
                navLinkClassName,
                isActive
                  ? 'bg-accent font-semibold text-accent-foreground'
                  : 'text-ground hover:bg-ink-soft',
              )
            }
          >
            <span>{link.label}</span>
            {link.badge ? <NewRequestsBadge count={link.badge} /> : null}
          </NavLink>
        ))}
      </nav>

      <div className="mt-auto flex flex-col gap-1 pt-6 text-sm font-light">
        <Link
          to={`/${language}`}
          className="flex min-h-[44px] items-center rounded-[14px] px-3 text-lilac transition-colors hover:text-ground"
        >
          {t('admin.nav.publicSite')}
        </Link>
        <button
          type="button"
          onClick={toggle}
          aria-label={t('admin.nav.switchLanguageAria')}
          className="flex min-h-[44px] items-center rounded-[14px] px-3 text-start text-lilac transition-colors hover:text-ground"
        >
          {t('admin.nav.switchLanguage')}
        </button>
        <SystemStatus />
        <button
          type="button"
          onClick={() => void signOut()}
          disabled={logout.isPending}
          className="flex min-h-[44px] items-center rounded-[14px] px-3 text-start text-lilac transition-colors hover:text-ground disabled:opacity-50"
        >
          {t('admin.nav.logout')}
        </button>
      </div>
    </aside>
  );
}

/** The butter badge of the reference, with the full sentence for screen readers. */
function NewRequestsBadge({ count }: { count: number }) {
  const { t } = useTranslation();

  return (
    <>
      <span
        aria-hidden="true"
        className="rounded-full bg-butter px-2.5 py-0.5 text-[12px] font-bold text-ink"
      >
        {count}
      </span>
      <span className="sr-only">{t('admin.nav.newRequests', { count })}</span>
    </>
  );
}

/**
 * Database and media folder from `/health`. The report is unavailable while the API itself is down (a 503
 * arrives without its body), so a failed request reads as a problem with both.
 */
function SystemStatus() {
  const { t } = useTranslation();
  const health = useHealth();

  const rows = [
    { label: t('admin.status.database'), verdict: healthVerdict(health, HEALTH_CHECKS.database) },
    { label: t('admin.status.media'), verdict: healthVerdict(health, HEALTH_CHECKS.media) },
  ];

  return (
    <section aria-label={t('admin.status.title')} className="px-3 py-3 text-[13px]">
      <ul className="m-0 flex list-none flex-col gap-1.5 p-0">
        {rows.map((row) => (
          <li key={row.label} className="flex items-center gap-2">
            <span
              aria-hidden="true"
              className={cn(
                'size-2 shrink-0 rounded-full',
                row.verdict === 'ok' && 'bg-sage',
                row.verdict === 'problem' && 'bg-accent',
                row.verdict === 'loading' && 'bg-lilac/50',
              )}
            />
            <span className="text-lilac">{row.label}</span>
            <span
              className={cn('ms-auto font-semibold', row.verdict === 'loading' && 'text-lilac/70')}
            >
              {t(`admin.status.${row.verdict}`)}
            </span>
          </li>
        ))}
      </ul>
    </section>
  );
}
