import { env } from '@/env'
import { httpHttpClientFactory } from '@/services/factories/http-client-factory'
import { PracticeService } from './practice-service'

const apiClient = httpHttpClientFactory(env.VITE_API_URL)

export const practiceService = new PracticeService(apiClient)
