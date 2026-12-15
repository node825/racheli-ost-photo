import { useSuspenseInfiniteQuery, useSuspenseQuery } from '@tanstack/react-query';

import { queryKeys } from '@/api/query-keys';
import { useLanguage } from '@/hooks/useLanguage';
import { PHOTOS_PAGE_SIZE, photosService } from '@/services/photos.service';

/** Published photos of one category (or all), 24 per page, loaded with a "load more" button. */
export function usePhotos(categorySlug: string | null) {
  const language = useLanguage();

  return useSuspenseInfiniteQuery({
    queryKey: queryKeys.photos.list(categorySlug, language),
    queryFn: ({ pageParam, signal }) =>
      photosService.list(
        { categorySlug, page: pageParam, pageSize: PHOTOS_PAGE_SIZE },
        language,
        signal,
      ),
    initialPageParam: 1,
    getNextPageParam: (lastPage) => (lastPage.hasMore ? lastPage.page + 1 : undefined),
    staleTime: 60_000,
  });
}

export function useFeaturedPhotos() {
  const language = useLanguage();

  return useSuspenseQuery({
    queryKey: queryKeys.photos.featured(language),
    queryFn: ({ signal }) => photosService.featured(language, signal),
    staleTime: 60_000,
  });
}
