import { env } from '@/env'
import { httpHttpClientFactory } from '@/services/factories/http-client-factory'
import { AuthService } from './auth-service'

const apiClient = httpHttpClientFactory(env.VITE_API_URL)

export const authService = new AuthService(apiClient)
