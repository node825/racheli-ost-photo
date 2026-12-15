import {
  keepPreviousData,
  useMutation,
  useQuery,
  useQueryClient,
  type QueryClient,
} from '@tanstack/react-query';
import { useState } from 'react';

import { queryKeys, type AdminPhotoFilters } from '@/api/query-keys';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { adminPhotosService } from '@/services/admin-photos.service';
import type { SortOrderItem, UpdatePhotoRequest } from '@/types/api';

/**
 * The admin photo grid. Not a Suspense query on purpose: changing a filter changes the key, and keeping the
 * previous grid on screen until the next one arrives beats blanking it behind a skeleton on every click.
 */
export function useAdminPhotos(filters: AdminPhotoFilters) {
  const language = useCurrentLanguage();

  return useQuery({
    queryKey: queryKeys.admin.photos.list(filters, language),
    queryFn: ({ signal }) => adminPhotosService.list(filters, language, signal),
    placeholderData: keepPreviousData,
  });
}

/**
 * Every cache a photo change touches: the admin grid, the public gallery, the public categories (published
 * counts and covers) and the dashboard numbers. One function, so no mutation forgets one of them.
 */
async function invalidatePhotoCaches(queryClient: QueryClient): Promise<void> {
  await Promise.all([
    queryClient.invalidateQueries({ queryKey: queryKeys.admin.photos.all }),
    queryClient.invalidateQueries({ queryKey: queryKeys.photos.all }),
    queryClient.invalidateQueries({ queryKey: queryKeys.categories.root }),
    queryClient.invalidateQueries({ queryKey: queryKeys.admin.dashboard.root }),
  ]);
}

export interface UploadPhotosVariables {
  categoryId: string;
  files: File[];
}

/** Uploads a batch into one category. `progress` (0 to 100) feeds the progress bar and restarts per batch. */
export function useUploadPhotos() {
  const queryClient = useQueryClient();
  const [progress, setProgress] = useState(0);

  const mutation = useMutation({
    mutationFn: ({ categoryId, files }: UploadPhotosVariables) =>
      adminPhotosService.upload(categoryId, files, setProgress),
    // A new batch starts from zero, even while the bar still shows the previous one at 100.
    onMutate: () => setProgress(0),
    onSuccess: () => invalidatePhotoCaches(queryClient),
  });

  return { ...mutation, progress };
}

export interface UpdatePhotoVariables {
  id: string;
  body: UpdatePhotoRequest;
}

export function useUpdatePhoto() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: ({ id, body }: UpdatePhotoVariables) =>
      adminPhotosService.update(id, body, language),
    onSuccess: () => invalidatePhotoCaches(queryClient),
  });
}

export function useReorderPhotos() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (items: SortOrderItem[]) => adminPhotosService.reorder(items),
    onSuccess: () => invalidatePhotoCaches(queryClient),
  });
}

export interface SetPhotoPublishedVariables {
  id: string;
  isPublished: boolean;
}

export function useSetPhotoPublished() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: ({ id, isPublished }: SetPhotoPublishedVariables) =>
      adminPhotosService.setPublished(id, isPublished, language),
    onSuccess: () => invalidatePhotoCaches(queryClient),
  });
}

export function useDeletePhoto() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => adminPhotosService.remove(id),
    onSuccess: () => invalidatePhotoCaches(queryClient),
  });
}
