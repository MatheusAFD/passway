import type { HttpClient } from '@/types/http'
import type {
  SetStudyRoutineRequest,
  StudyRoutineResponse,
  StudyWeekResponse,
} from '@repo/api-types'

export type SetSessionCompletedParams = {
  id: string
  isCompleted: boolean
}

export type IStudyPlanService = {
  getRoutine(): Promise<[Error | null, StudyRoutineResponse | null]>
  setRoutine(data: SetStudyRoutineRequest): Promise<[Error | null, StudyRoutineResponse | null]>
  ensureWeek(): Promise<[Error | null, StudyWeekResponse | null]>
  setSessionCompleted(params: SetSessionCompletedParams): Promise<[Error | null, null]>
}

export class StudyPlanService implements IStudyPlanService {
  constructor(readonly httpClient: HttpClient) {}

  async getRoutine(): Promise<[Error | null, StudyRoutineResponse | null]> {
    const [error, response] = await this.httpClient.request<StudyRoutineResponse>({
      url: '/api/study-plan/routine',
      method: 'GET',
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }

  async setRoutine(
    data: SetStudyRoutineRequest,
  ): Promise<[Error | null, StudyRoutineResponse | null]> {
    const [error, response] = await this.httpClient.request<StudyRoutineResponse>({
      url: '/api/study-plan/routine',
      method: 'PUT',
      body: data,
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }

  async ensureWeek(): Promise<[Error | null, StudyWeekResponse | null]> {
    const [error, response] = await this.httpClient.request<StudyWeekResponse>({
      url: '/api/study-plan/week',
      method: 'PUT',
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }

  async setSessionCompleted({
    id,
    isCompleted,
  }: SetSessionCompletedParams): Promise<[Error | null, null]> {
    const [error] = await this.httpClient.request<null>({
      url: `/api/study-plan/sessions/${id}/completion`,
      method: isCompleted ? 'PUT' : 'DELETE',
    })

    return [error, null]
  }
}
