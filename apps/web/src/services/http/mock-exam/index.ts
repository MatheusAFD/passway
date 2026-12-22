import { env } from '@/env'
import { httpHttpClientFactory } from '@/services/factories/http-client-factory'
import { MockExamService } from './mock-exam-service'

const apiClient = httpHttpClientFactory(env.VITE_API_URL)

export const mockExamService = new MockExamService(apiClient)
