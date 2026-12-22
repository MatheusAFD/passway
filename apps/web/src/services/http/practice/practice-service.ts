import type { HttpClient } from '@/types/http'
import type {
  AnswerResultResponse,
  PracticeMode,
  PracticeProgressResponse,
  PracticeQuestionResponse,
  SubmitAnswerRequest,
} from '@repo/api-types'

export type NextQuestionParams = {
  subject?: string
  topic?: string
  mode?: PracticeMode
  after?: string
}

export type IPracticeService = {
  getNextQuestion(
    params: NextQuestionParams,
  ): Promise<[Error | null, PracticeQuestionResponse | null]>
  submitAnswer(data: SubmitAnswerRequest): Promise<[Error | null, AnswerResultResponse | null]>
  getProgress(): Promise<[Error | null, PracticeProgressResponse | null]>
}

export class PracticeService implements IPracticeService {
  constructor(readonly httpClient: HttpClient) {}

  async getNextQuestion({
    subject,
    topic,
    mode,
    after,
  }: NextQuestionParams): Promise<[Error | null, PracticeQuestionResponse | null]> {
    const [error, response] = await this.httpClient.request<PracticeQuestionResponse | null>({
      url: '/api/practice/questions/next',
      method: 'GET',
      params: {
        ...(subject && { subject }),
        ...(topic && { topic }),
        ...(mode && { mode }),
        ...(after && { after }),
      },
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }

  async submitAnswer(
    data: SubmitAnswerRequest,
  ): Promise<[Error | null, AnswerResultResponse | null]> {
    const [error, response] = await this.httpClient.request<AnswerResultResponse>({
      url: '/api/practice/answers',
      method: 'POST',
      body: data,
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }

  async getProgress(): Promise<[Error | null, PracticeProgressResponse | null]> {
    const [error, response] = await this.httpClient.request<PracticeProgressResponse>({
      url: '/api/practice/progress',
      method: 'GET',
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }
}
