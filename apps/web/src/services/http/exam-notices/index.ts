import { env } from '@/env'
import { httpHttpClientFactory } from '@/services/factories/http-client-factory'
import { ExamNoticesService } from './exam-notices-service'

const apiClient = httpHttpClientFactory(env.VITE_API_URL)

export const examNoticesService = new ExamNoticesService(apiClient)
