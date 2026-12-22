import type { HttpClient } from '@/types/http'
import type {
  MockExamOptionsResponse,
  MockExamResponse,
  MockExamResultResponse,
  MockExamStartedResponse,
  StartMockExamRequest,
} from '@repo/api-types'

export type SetChoiceParams = {
  id: string
  position: number
  choice: string | null
}

export type IMockExamService = {
  getOptions(): Promise<[Error | null, MockExamOptionsResponse | null]>
  start(data: StartMockExamRequest): Promise<[Error | null, MockExamStartedResponse | null]>
  get(id: string): Promise<[Error | null, MockExamResponse | null]>
  setChoice(params: SetChoiceParams): Promise<[Error | null, null]>
  submit(id: string): Promise<[Error | null, null]>
  discard(id: string): Promise<[Error | null, null]>
  getResult(id: string): Promise<[Error | null, MockExamResultResponse | null]>
}

export class MockExamService implements IMockExamService {
  constructor(readonly httpClient: HttpClient) {}

  async getOptions(): Promise<[Error | null, MockExamOptionsResponse | null]> {
    const [error, response] = await this.httpClient.request<MockExamOptionsResponse>({
      url: '/api/mock-exams',
      method: 'GET',
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }

  async start(data: StartMockExamRequest): Promise<[Error | null, MockExamStartedResponse | null]> {
    const [error, response] = await this.httpClient.request<MockExamStartedResponse>({
      url: '/api/mock-exams',
      method: 'POST',
      body: data,
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }

  async get(id: string): Promise<[Error | null, MockExamResponse | null]> {
    const [error, response] = await this.httpClient.request<MockExamResponse>({
      url: `/api/mock-exams/${id}`,
      method: 'GET',
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }

  async setChoice({ id, position, choice }: SetChoiceParams): Promise<[Error | null, null]> {
    const [error] = await this.httpClient.request<null>({
      url: `/api/mock-exams/${id}/questions/${position}/choice`,
      ...(choice === null ? { method: 'DELETE' } : { method: 'PUT', body: { choice } }),
    })

    return [error, null]
  }

  async submit(id: string): Promise<[Error | null, null]> {
    const [error] = await this.httpClient.request<null>({
      url: `/api/mock-exams/${id}/submission`,
      method: 'PUT',
    })

    return [error, null]
  }

  async discard(id: string): Promise<[Error | null, null]> {
    const [error] = await this.httpClient.request<null>({
      url: `/api/mock-exams/${id}`,
      method: 'DELETE',
    })

    return [error, null]
  }

  async getResult(id: string): Promise<[Error | null, MockExamResultResponse | null]> {
    const [error, response] = await this.httpClient.request<MockExamResultResponse>({
      url: `/api/mock-exams/${id}/result`,
      method: 'GET',
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }
}
