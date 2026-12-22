import type { HttpClient } from '@/types/http'
import type { SetStudyGoalRequest, StudyGoalResponse } from '@repo/api-types'

export type IStudyGoalService = {
  get(): Promise<[Error | null, StudyGoalResponse | null]>
  set(data: SetStudyGoalRequest): Promise<[Error | null, StudyGoalResponse | null]>
}

export class StudyGoalService implements IStudyGoalService {
  constructor(readonly httpClient: HttpClient) {}

  async get(): Promise<[Error | null, StudyGoalResponse | null]> {
    const [error, response] = await this.httpClient.request<StudyGoalResponse | null>({
      url: '/api/study-goal',
      method: 'GET',
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }

  async set(data: SetStudyGoalRequest): Promise<[Error | null, StudyGoalResponse | null]> {
    const [error, response] = await this.httpClient.request<StudyGoalResponse>({
      url: '/api/study-goal',
      method: 'PUT',
      body: data,
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }
}
