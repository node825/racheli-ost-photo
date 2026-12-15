import { useSuspenseQuery } from '@tanstack/react-query';

import { queryKeys } from '@/api/query-keys';
import { useLanguage } from '@/hooks/useLanguage';
import { categoriesService } from '@/services/categories.service';

export function useCategories() {
  const language = useLanguage();

  return useSuspenseQuery({
    queryKey: queryKeys.categories.all(language),
    queryFn: ({ signal }) => categoriesService.list(language, signal),
    staleTime: 60_000,
  });
}

export function useCategory(slug: string) {
  const language = useLanguage();

  return useSuspenseQuery({
    queryKey: queryKeys.categories.bySlug(slug, language),
    queryFn: ({ signal }) => categoriesService.bySlug(slug, language, signal),
    staleTime: 60_000,
  });
}
