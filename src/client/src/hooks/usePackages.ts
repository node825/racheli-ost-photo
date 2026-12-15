import { useSuspenseQuery } from '@tanstack/react-query';

import { queryKeys } from '@/api/query-keys';
import { useLanguage } from '@/hooks/useLanguage';
import { packagesService } from '@/services/packages.service';

export function usePackages() {
  const language = useLanguage();

  return useSuspenseQuery({
    queryKey: queryKeys.packages(language),
    queryFn: ({ signal }) => packagesService.list(language, signal),
    staleTime: 5 * 60_000,
  });
}
