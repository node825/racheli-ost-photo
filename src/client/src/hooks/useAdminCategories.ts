import {
  useMutation,
  useQueryClient,
  useSuspenseQuery,
  type QueryClient,
} from '@tanstack/react-query';

import { queryKeys } from '@/api/query-keys';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { adminCategoriesService } from '@/services/admin-categories.service';
import type { CreateCategoryRequest, SortOrderItem, UpdateCategoryRequest } from '@/types/api';

/** Every category for the Catalog screen, inactive ones included. */
export function useAdminCategories() {
  const language = useCurrentLanguage();

  return useSuspenseQuery({
    queryKey: queryKeys.admin.categories(language),
    queryFn: ({ signal }) => adminCategoriesService.list(language, signal),
  });
}

/**
 * A category change reaches the admin list, the public gallery cards and the admin photo grid, whose
 * category filter and photo rows show category names and active states.
 */
async function invalidateCategoryCaches(queryClient: QueryClient): Promise<void> {
  await Promise.all([
    queryClient.invalidateQueries({ queryKey: queryKeys.admin.categories.root }),
    queryClient.invalidateQueries({ queryKey: queryKeys.categories.root }),
    queryClient.invalidateQueries({ queryKey: queryKeys.admin.photos.all }),
  ]);
}

export function useCreateCategory() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: (body: CreateCategoryRequest) => adminCategoriesService.create(body, language),
    onSuccess: () => invalidateCategoryCaches(queryClient),
  });
}

export interface UpdateCategoryVariables {
  id: string;
  body: UpdateCategoryRequest;
}

export function useUpdateCategory() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: ({ id, body }: UpdateCategoryVariables) =>
      adminCategoriesService.update(id, body, language),
    onSuccess: () => invalidateCategoryCaches(queryClient),
  });
}

export function useReorderCategories() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (items: SortOrderItem[]) => adminCategoriesService.reorder(items),
    onSuccess: () => invalidateCategoryCaches(queryClient),
  });
}

export interface SetCategoryActiveVariables {
  id: string;
  isActive: boolean;
}

export function useSetCategoryActive() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: ({ id, isActive }: SetCategoryActiveVariables) =>
      adminCategoriesService.setActive(id, isActive, language),
    onSuccess: () => invalidateCategoryCaches(queryClient),
  });
}

/** The ApiError 409 `category.has_published_photos` is left to the screen, which explains it. */
export function useDeleteCategory() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => adminCategoriesService.remove(id),
    onSuccess: () => invalidateCategoryCaches(queryClient),
  });
}
