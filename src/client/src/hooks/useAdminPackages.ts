import {
  useMutation,
  useQueryClient,
  useSuspenseQuery,
  type QueryClient,
} from '@tanstack/react-query';

import { queryKeys } from '@/api/query-keys';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { adminPackagesService } from '@/services/admin-packages.service';
import type { CreatePackageRequest, SortOrderItem, UpdatePackageRequest } from '@/types/api';

/** Every package for the Catalog screen, inactive ones included. */
export function useAdminPackages() {
  const language = useCurrentLanguage();

  return useSuspenseQuery({
    queryKey: queryKeys.admin.packages(language),
    queryFn: ({ signal }) => adminPackagesService.list(language, signal),
  });
}

/** A package change reaches the admin list and the public Packages page (and the booking form's select). */
async function invalidatePackageCaches(queryClient: QueryClient): Promise<void> {
  await Promise.all([
    queryClient.invalidateQueries({ queryKey: queryKeys.admin.packages.root }),
    queryClient.invalidateQueries({ queryKey: queryKeys.packages.root }),
  ]);
}

export function useCreatePackage() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: (body: CreatePackageRequest) => adminPackagesService.create(body, language),
    onSuccess: () => invalidatePackageCaches(queryClient),
  });
}

export interface UpdatePackageVariables {
  id: string;
  body: UpdatePackageRequest;
}

export function useUpdatePackage() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: ({ id, body }: UpdatePackageVariables) =>
      adminPackagesService.update(id, body, language),
    onSuccess: () => invalidatePackageCaches(queryClient),
  });
}

export interface SetPackageActiveVariables {
  id: string;
  isActive: boolean;
}

export function useSetPackageActive() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: ({ id, isActive }: SetPackageActiveVariables) =>
      adminPackagesService.setActive(id, isActive, language),
    onSuccess: () => invalidatePackageCaches(queryClient),
  });
}

export function useReorderPackages() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (items: SortOrderItem[]) => adminPackagesService.reorder(items),
    onSuccess: () => invalidatePackageCaches(queryClient),
  });
}
