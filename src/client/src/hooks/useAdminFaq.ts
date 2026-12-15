import {
  useMutation,
  useQueryClient,
  useSuspenseQuery,
  type QueryClient,
} from '@tanstack/react-query';

import { queryKeys } from '@/api/query-keys';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { adminFaqService } from '@/services/admin-faq.service';
import type { FaqItemRequest, SortOrderItem } from '@/types/api';

/** Every FAQ item for the Content screen, inactive ones included, as a flat list. */
export function useAdminFaq() {
  const language = useCurrentLanguage();

  return useSuspenseQuery({
    queryKey: queryKeys.admin.faq(language),
    queryFn: ({ signal }) => adminFaqService.list(language, signal),
  });
}

/** A FAQ change reaches the admin list and the public FAQ page (and the mini-FAQ on Packages). */
async function invalidateFaqCaches(queryClient: QueryClient): Promise<void> {
  await Promise.all([
    queryClient.invalidateQueries({ queryKey: queryKeys.admin.faq.root }),
    queryClient.invalidateQueries({ queryKey: queryKeys.faq.root }),
  ]);
}

export function useCreateFaqItem() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: (body: FaqItemRequest) => adminFaqService.create(body, language),
    onSuccess: () => invalidateFaqCaches(queryClient),
  });
}

export interface UpdateFaqItemVariables {
  id: string;
  body: FaqItemRequest;
}

export function useUpdateFaqItem() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: ({ id, body }: UpdateFaqItemVariables) =>
      adminFaqService.update(id, body, language),
    onSuccess: () => invalidateFaqCaches(queryClient),
  });
}

export function useDeleteFaqItem() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => adminFaqService.remove(id),
    onSuccess: () => invalidateFaqCaches(queryClient),
  });
}

export function useReorderFaq() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (items: SortOrderItem[]) => adminFaqService.reorder(items),
    onSuccess: () => invalidateFaqCaches(queryClient),
  });
}
