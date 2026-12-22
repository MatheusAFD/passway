import type { ApiError } from '@/services/error'
import type { HttpClient } from '@/types/http'
import type { MagicLinkRequest, MeResponse, VerifyMagicLinkRequest } from '@repo/api-types'

export type IAuthService = {
  requestLink(data: MagicLinkRequest): Promise<[ApiError | null, null]>
  verify(data: VerifyMagicLinkRequest): Promise<[ApiError | null, null]>
  signOut(): Promise<[ApiError | null, null]>
  getSession(headers?: Record<string, string>): Promise<[ApiError | null, MeResponse | null]>
}

export class AuthService implements IAuthService {
  constructor(readonly httpClient: HttpClient) {}

  async requestLink(data: MagicLinkRequest): Promise<[ApiError | null, null]> {
    const [error] = await this.httpClient.request<null>({
      url: '/api/auth/magic-link',
      method: 'POST',
      body: data,
    })

    return [error, null]
  }

  async verify(data: VerifyMagicLinkRequest): Promise<[ApiError | null, null]> {
    const [error] = await this.httpClient.request<null>({
      url: '/api/auth/magic-link/verify',
      method: 'POST',
      body: data,
    })

    return [error, null]
  }

  async signOut(): Promise<[ApiError | null, null]> {
    const [error] = await this.httpClient.request<null>({
      url: '/api/auth/logout',
      method: 'POST',
    })

    return [error, null]
  }

  async getSession(
    headers?: Record<string, string>,
  ): Promise<[ApiError | null, MeResponse | null]> {
    const [error, response] = await this.httpClient.request<MeResponse>({
      url: '/api/auth/me',
      method: 'GET',
      headers,
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }
}
