import { useTranslation } from 'react-i18next';

import { useOnlineStatus } from '@/hooks/useOnlineStatus';

/** Shown at the very top while the browser is offline. Forms read the same hook and disable themselves. */
export function OfflineBanner() {
  const { t } = useTranslation();
  const online = useOnlineStatus();

  if (online) {
    return null;
  }

  return (
    <div
      role="status"
      className="bg-butter px-5 py-3 text-center text-[15px] font-semibold text-ink"
    >
      {t('common.offline')}
    </div>
  );
}
