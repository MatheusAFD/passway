import type { Page, Route } from '@playwright/test'
import type {
  ConfirmExamNoticeRequest,
  ExamNoticeDetailResponse,
  ExamNoticeDraftResponse,
  ExamNoticeSummaryResponse,
  NoticeReviewResponse,
} from '../../../packages/api-types/src'

export const addedSlug = 'ode-2027-analista-a1b2c3'
export const addedName = 'ODE 2027: Analista'

const summary: ExamNoticeSummaryResponse = {
  slug: addedSlug,
  name: addedName,
  organization: 'Órgão de Exemplo',
  board: 'Banca de Exemplo',
  year: 2027,
  examDate: null,
  subjectCount: 2,
  isOwn: true,
}

const detail: ExamNoticeDetailResponse = {
  ...summary,
  subjects: [
    {
      name: 'Língua Portuguesa',
      weight: 1,
      questionCount: 25,
      isQuestionCountEstimated: true,
      examShare: 0.5,
      items: [{ text: '1 Crase.', topics: [] }],
    },
  ],
}

const review: NoticeReviewResponse = {
  id: '6f1c1f0a-0000-4000-8000-000000000001',
  positionName: 'ANALISTA',
  rules: {
    name: addedName,
    organization: 'Órgão de Exemplo',
    board: null,
    year: 2027,
    examDate: null,
    durationMinutes: 240,
    wrongAnswerPenalty: null,
    minimumScore: null,
  },
  subjects: [
    {
      id: 's1',
      name: 'Língua Portuguesa',
      isConditionUnclear: false,
      questionCount: 25,
      isQuestionCountEstimated: true,
      weight: 1,
      items: [
        {
          id: 'i1',
          text: '1 Crase.',
          topics: [{ match: 'Same', slug: 'crase', name: null, difference: null }],
        },
        {
          id: 'i2',
          text: '2 Pontuação.',
          topics: [
            {
              match: 'Similar',
              slug: 'pontuacao',
              name: 'Pontuação em textos oficiais',
              difference: 'Aqui cobra também a pontuação em textos oficiais.',
            },
          ],
        },
        { id: 'i3', text: '3 Coesão textual.', topics: [] },
      ],
    },
    {
      id: 's2',
      name: 'Direito Administrativo',
      isConditionUnclear: true,
      questionCount: 25,
      isQuestionCountEstimated: true,
      weight: 1,
      items: [
        {
          id: 'i4',
          text: '1 Atos administrativos.',
          topics: [{ match: 'New', slug: null, name: 'Atos administrativos', difference: null }],
        },
        {
          id: 'i5',
          text: '2 Licitações e contratos administrativos, com as regras de dispensa e de inexigibilidade, as modalidades e as fases da contratação pública.',
          topics: [{ match: 'Same', slug: 'licitacoes', name: null, difference: null }],
        },
      ],
    },
  ],
  skippedSubjects: ['Atualidades'],
  knownTopics: [
    {
      slug: 'crase',
      name: 'Crase',
      subjectName: 'Língua Portuguesa',
      examNoticeName: 'Exemplo: Técnico Judiciário',
      text: '4 Emprego do sinal indicativo de crase.',
    },
    {
      slug: 'pontuacao',
      name: 'Pontuação',
      subjectName: 'Língua Portuguesa',
      examNoticeName: 'Exemplo: Técnico Judiciário',
      text: '5 Emprego dos sinais de pontuação.',
    },
    {
      slug: 'licitacoes',
      name: 'Licitações e contratos',
      subjectName: 'Direito Administrativo',
      examNoticeName: null,
      text: null,
    },
  ],
}

const positions = [
  { number: 1, name: 'ANALISTA' },
  { number: 2, name: 'TÉCNICO' },
]

function reply(route: Route, status: number, body?: object) {
  const origin = route.request().headers().origin ?? '*'
  return route.fulfill({
    status,
    headers: {
      'Access-Control-Allow-Origin': origin,
      'Access-Control-Allow-Credentials': 'true',
    },
    contentType: status < 400 ? 'application/json' : 'application/problem+json',
    body: body ? JSON.stringify(body) : '',
  })
}

export interface UploadMockOptions {
  refusal?: string
  hasNoPositions?: boolean
  hasOwnNotice?: boolean
}

export async function mockExamNoticeUpload(page: Page, options: UploadMockOptions = {}) {
  let draft: ExamNoticeDraftResponse | null = null
  let hasOwnNotice = options.hasOwnNotice ?? false
  const calls: {
    uploadType?: string
    analysis?: unknown
    confirmation?: ConfirmExamNoticeRequest
  } = {}

  await page.route(/\/api\/exam-notice-draft(\/\w+)?$/, async (route) => {
    const request = route.request()
    const { pathname } = new URL(request.url())
    const method = request.method()

    if (pathname.endsWith('/analysis')) {
      calls.analysis = request.postDataJSON()
      draft = { pageCount: 12, positions, review }
      return reply(route, 200, draft)
    }
    if (pathname.endsWith('/confirmation')) {
      calls.confirmation = request.postDataJSON()
      draft = null
      hasOwnNotice = true
      return reply(route, 201, { slug: addedSlug, isStudying: true })
    }
    if (method === 'DELETE') {
      draft = null
      return reply(route, 204)
    }
    if (method === 'POST') {
      calls.uploadType = request.headers()['content-type']
      if (options.refusal) return reply(route, 422, { status: 422, detail: options.refusal })
      draft = { pageCount: 12, positions: options.hasNoPositions ? [] : positions, review: null }
      return reply(route, 200, draft)
    }
    return draft
      ? reply(route, 200, draft)
      : reply(route, 404, { status: 404, detail: 'Não há edital em andamento.' })
  })

  await page.route(/\/api\/exam-notices$/, async (route) => {
    const response = await route.fetch()
    const notices: ExamNoticeSummaryResponse[] = await response.json()
    await route.fulfill({
      response,
      json: hasOwnNotice ? [...notices, summary] : notices,
    })
  })

  await page.route(new RegExp(`/api/exam-notices/${addedSlug}$`), (route) => {
    if (route.request().method() === 'DELETE') {
      hasOwnNotice = false
      return reply(route, 204)
    }
    return reply(route, 200, detail)
  })

  return calls
}
