import { useSuspenseQuery } from '@tanstack/react-query';

import { queryKeys } from '@/api/query-keys';
import { useLanguage } from '@/hooks/useLanguage';
import { faqService } from '@/services/faq.service';

export function useFaq() {
  const language = useLanguage();

  return useSuspenseQuery({
    queryKey: queryKeys.faq(language),
    queryFn: ({ signal }) => faqService.list(language, signal),
    staleTime: 5 * 60_000,
  });
}
