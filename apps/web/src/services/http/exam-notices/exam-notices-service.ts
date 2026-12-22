import type { HttpClient } from '@/types/http'
import type { ExamNoticeDetailResponse, ExamNoticeSummaryResponse } from '@repo/api-types'

export type IExamNoticesService = {
  list(): Promise<[Error | null, ExamNoticeSummaryResponse[] | null]>
  get(slug: string): Promise<[Error | null, ExamNoticeDetailResponse | null]>
}

export class ExamNoticesService implements IExamNoticesService {
  constructor(readonly httpClient: HttpClient) {}

  async list(): Promise<[Error | null, ExamNoticeSummaryResponse[] | null]> {
    const [error, response] = await this.httpClient.request<ExamNoticeSummaryResponse[]>({
      url: '/api/exam-notices',
      method: 'GET',
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }

  async get(slug: string): Promise<[Error | null, ExamNoticeDetailResponse | null]> {
    const [error, response] = await this.httpClient.request<ExamNoticeDetailResponse>({
      url: `/api/exam-notices/${encodeURIComponent(slug)}`,
      method: 'GET',
    })

    if (error || !response) return [error, null]
    return [null, response.data]
  }
}
