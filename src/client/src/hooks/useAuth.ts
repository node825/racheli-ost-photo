import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router';

import { queryKeys } from '@/api/query-keys';
import { LOGIN_REDIRECT } from '@/lib/auth-redirect';
import { authService } from '@/services/auth.service';
import { isSessionActive, useAuthStore } from '@/stores/auth.store';
import type { LoginRequest } from '@/types/api';

/** What the UI needs to know about the session, without handing out the token itself. */
export function useAuth() {
  const accessToken = useAuthStore((state) => state.accessToken);
  const expiresAt = useAuthStore((state) => state.expiresAt);
  const rememberMe = useAuthStore((state) => state.rememberMe);

  return {
    isAuthenticated: isSessionActive({ accessToken, expiresAt }),
    expiresAt,
    rememberMe,
  };
}

export interface LoginVariables {
  credentials: LoginRequest;
  rememberMe: boolean;
}

/**
 * Signs the admin in. The ApiError is passed through untouched so the Login screen can map
 * `auth.invalid_credentials`, `auth.locked` and the field errors onto the form.
 */
export function useLogin() {
  const signIn = useAuthStore((state) => state.signIn);
  const signOut = useAuthStore((state) => state.signOut);

  return useMutation({
    mutationFn: ({ credentials }: LoginVariables) => {
      // A leftover expired token must not ride along on the login request: the HTTP client reads a 401 on
      // a request that carried a bearer token as "session expired", and a wrong password would look like one.
      signOut();
      return authService.login(credentials);
    },
    onSuccess: (session, { rememberMe }) => signIn(session, rememberMe),
  });
}

/**
 * Signs the admin out. The server keeps no session state, so a failed logout call changes nothing: the
 * local session is cleared either way, the cached admin identity is dropped and the admin lands on the
 * login screen. The AdminLayout shows the `admin.auth.loggedOut` toast.
 */
export function useLogout() {
  const signOut = useAuthStore((state) => state.signOut);
  const queryClient = useQueryClient();
  const navigate = useNavigate();

  return useMutation({
    mutationFn: async () => {
      try {
        await authService.logout();
      } catch {
        // The token may already be expired or the server unreachable; signing out locally is what counts.
      }
    },
    onSuccess: () => {
      signOut();
      // Everything the admin saw is private: drop the auth and admin caches before the login screen shows.
      queryClient.removeQueries({ queryKey: queryKeys.auth.all });
      queryClient.removeQueries({ queryKey: queryKeys.admin.all });
      void navigate(LOGIN_REDIRECT.path, { replace: true });
    },
  });
}

/** The signed-in admin from `/auth/me`; only asked while a session is active. */
export function useCurrentAdmin() {
  const { isAuthenticated } = useAuth();

  return useQuery({
    queryKey: queryKeys.auth.me(),
    queryFn: authService.me,
    enabled: isAuthenticated,
  });
}
