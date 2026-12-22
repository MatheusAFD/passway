import { env } from '@/env'
import { httpHttpClientFactory } from '@/services/factories/http-client-factory'
import { StudyGoalService } from './study-goal-service'

const apiClient = httpHttpClientFactory(env.VITE_API_URL)

export const studyGoalService = new StudyGoalService(apiClient)
