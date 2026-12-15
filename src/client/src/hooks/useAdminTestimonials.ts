import {
  useMutation,
  useQueryClient,
  useSuspenseQuery,
  type QueryClient,
} from '@tanstack/react-query';

import { queryKeys } from '@/api/query-keys';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { adminTestimonialsService } from '@/services/admin-testimonials.service';
import type { CreateTestimonialRequest, UpdateTestimonialRequest } from '@/types/api';

/** Every testimonial for the Content screen, unpublished ones included. */
export function useAdminTestimonials() {
  const language = useCurrentLanguage();

  return useSuspenseQuery({
    queryKey: queryKeys.admin.testimonials(language),
    queryFn: ({ signal }) => adminTestimonialsService.list(language, signal),
  });
}

/** A testimonial change reaches the admin list and the public About and Home teasers. */
async function invalidateTestimonialCaches(queryClient: QueryClient): Promise<void> {
  await Promise.all([
    queryClient.invalidateQueries({ queryKey: queryKeys.admin.testimonials.root }),
    queryClient.invalidateQueries({ queryKey: queryKeys.testimonials.root }),
  ]);
}

export function useCreateTestimonial() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: (body: CreateTestimonialRequest) => adminTestimonialsService.create(body, language),
    onSuccess: () => invalidateTestimonialCaches(queryClient),
  });
}

export interface UpdateTestimonialVariables {
  id: string;
  body: UpdateTestimonialRequest;
}

export function useUpdateTestimonial() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: ({ id, body }: UpdateTestimonialVariables) =>
      adminTestimonialsService.update(id, body, language),
    onSuccess: () => invalidateTestimonialCaches(queryClient),
  });
}

export interface SetTestimonialPublishedVariables {
  id: string;
  isPublished: boolean;
}

export function useSetTestimonialPublished() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: ({ id, isPublished }: SetTestimonialPublishedVariables) =>
      adminTestimonialsService.setPublished(id, isPublished, language),
    onSuccess: () => invalidateTestimonialCaches(queryClient),
  });
}

export function useDeleteTestimonial() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => adminTestimonialsService.remove(id),
    onSuccess: () => invalidateTestimonialCaches(queryClient),
  });
}
