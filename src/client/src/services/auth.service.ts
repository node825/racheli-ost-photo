import { request } from '@/api/http-client';
import type { AdminUserDto, LoginRequest, LoginResponseDto } from '@/types/api';

export const authService = {
  /** Exchanges email and password for a JWT. 401 `auth.invalid_credentials`, 423 `auth.locked`. */
  login: (credentials: LoginRequest) =>
    request<LoginResponseDto>('/api/v1/auth/login', { method: 'POST', body: credentials }),

  /** Tells the server the session is over. It keeps no session state, so this only answers 204. */
  logout: () => request<void>('/api/v1/auth/logout', { method: 'POST' }),

  /** The admin behind the current token. */
  me: () => request<AdminUserDto>('/api/v1/auth/me'),
};
