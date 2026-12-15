import { useSuspenseQuery } from '@tanstack/react-query';

import { queryKeys } from '@/api/query-keys';
import { useLanguage } from '@/hooks/useLanguage';
import { testimonialsService } from '@/services/testimonials.service';

export function useTestimonials() {
  const language = useLanguage();

  return useSuspenseQuery({
    queryKey: queryKeys.testimonials(language),
    queryFn: ({ signal }) => testimonialsService.list(language, signal),
    staleTime: 5 * 60_000,
  });
}
