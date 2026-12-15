import type { ComponentType } from 'react';
import { createBrowserRouter, redirect, type RouteObject } from 'react-router';

import { AdminRoot } from '@/app/AdminRoot';
import { LanguageLayout } from '@/app/LanguageLayout';
import { AdminLayout } from '@/app/layouts/AdminLayout';
import { RequireAuth } from '@/app/RequireAuth';
import { NotFoundPage } from '@/features/system/NotFoundPage';
import { RouteErrorPage } from '@/features/system/RouteErrorPage';
import { DEFAULT_LANGUAGE } from '@/i18n';

type PageModule = Record<string, unknown>;

/** A lazily loaded page route with the shared error element, so a failing page keeps the shell. */
function page(
  path: string | undefined,
  load: () => Promise<PageModule>,
  exportName: string,
): RouteObject {
  return {
    ...(path === undefined ? { index: true as const } : { path }),
    errorElement: <RouteErrorPage />,
    lazy: async () => {
      const module = await load();
      return { Component: module[exportName] as ComponentType };
    },
  };
}

// URLs: /he/... and /en/...; the first segment is the language and / redirects to Hebrew.
// The admin lives at /admin with no language segment; it is declared before /:lang, and the
// router ranks the static segment above the dynamic one anyway, so "admin" is never read as a language.
export const routes: RouteObject[] = [
  {
    path: '/',
    loader: () => redirect(`/${DEFAULT_LANGUAGE}`),
  },
  {
    path: '/admin',
    element: <AdminRoot />,
    errorElement: <RouteErrorPage />,
    children: [
      page('login', () => import('@/features/admin/login/LoginPage'), 'LoginPage'),
      {
        element: <RequireAuth />,
        children: [
          {
            element: <AdminLayout />,
            children: [
              page(
                undefined,
                () => import('@/features/admin/dashboard/DashboardPage'),
                'DashboardPage',
              ),
              page('photos', () => import('@/features/admin/photos/PhotosPage'), 'PhotosPage'),
              page('catalog', () => import('@/features/admin/catalog/CatalogPage'), 'CatalogPage'),
              page(
                'bookings',
                () => import('@/features/admin/bookings/BookingsPage'),
                'BookingsPage',
              ),
              page('content', () => import('@/features/admin/content/ContentPage'), 'ContentPage'),
              { path: '*', element: <NotFoundPage /> },
            ],
          },
        ],
      },
    ],
  },
  {
    path: '/:lang',
    element: <LanguageLayout />,
    errorElement: <RouteErrorPage />,
    children: [
      page(undefined, () => import('@/features/home/HomePage'), 'HomePage'),
      page('gallery', () => import('@/features/gallery/GalleryPage'), 'GalleryPage'),
      page('gallery/:slug', () => import('@/features/gallery/CategoryPage'), 'CategoryPage'),
      page('packages', () => import('@/features/packages/PackagesPage'), 'PackagesPage'),
      page('about', () => import('@/features/about/AboutPage'), 'AboutPage'),
      page('faq', () => import('@/features/faq/FaqPage'), 'FaqPage'),
      page('booking', () => import('@/features/booking/BookingPage'), 'BookingPage'),
      { path: '*', element: <NotFoundPage /> },
    ],
  },
];

export const router = createBrowserRouter(routes);
