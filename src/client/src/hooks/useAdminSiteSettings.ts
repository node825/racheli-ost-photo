import { useMutation, useQueryClient, useSuspenseQuery } from '@tanstack/react-query';

import { queryKeys } from '@/api/query-keys';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { adminSiteSettingsService } from '@/services/admin-site-settings.service';
import type { UpdateSiteSettingsRequest } from '@/types/api';

/** The settings as the editor needs them, with both languages of every text. */
export function useAdminSiteSettings() {
  const language = useCurrentLanguage();

  return useSuspenseQuery({
    queryKey: queryKeys.admin.siteSettings(language),
    queryFn: ({ signal }) => adminSiteSettingsService.get(language, signal),
  });
}

/** Saves every setting at once. The public shell (header, footer, hero) re-reads them on the next render. */
export function useUpdateSiteSettings() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: (body: UpdateSiteSettingsRequest) =>
      adminSiteSettingsService.update(body, language),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: queryKeys.admin.siteSettings.root }),
        queryClient.invalidateQueries({ queryKey: queryKeys.siteSettings.root }),
      ]);
    },
  });
}
