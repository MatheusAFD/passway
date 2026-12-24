import type { NoticeReviewResponse } from '@repo/api-types'

export const review: NoticeReviewResponse = {
  id: 'review-1',
  positionName: 'Analista',
  rules: {
    name: 'ORG 2026: Analista',
    organization: 'Órgão de Exemplo',
    board: 'Banca',
    year: 2026,
    examDate: null,
    durationMinutes: 240,
    wrongAnswerPenalty: 1,
    minimumScore: null,
  },
  subjects: [
    {
      id: 's1',
      name: 'Língua Portuguesa',
      isConditionUnclear: false,
      questionCount: 10,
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
              name: 'Pontuação avançada',
              difference: 'Cobra mais.',
            },
          ],
        },
        { id: 'i3', text: '3 Coesão.', topics: [] },
      ],
    },
    {
      id: 's2',
      name: 'Direito Administrativo',
      isConditionUnclear: true,
      questionCount: 20,
      isQuestionCountEstimated: false,
      weight: 2,
      items: [
        {
          id: 'i4',
          text: '1 Atos e licitações.',
          topics: [
            { match: 'New', slug: null, name: 'Atos administrativos', difference: null },
            { match: 'Same', slug: 'licitacoes', name: null, difference: null },
          ],
        },
      ],
    },
  ],
  skippedSubjects: [{ name: 'Atualidades', text: '1 Temas atuais.' }],
  knownTopics: [
    {
      slug: 'crase',
      name: 'Crase',
      subjectName: 'Português',
      examNoticeName: 'STM 2025: Técnico',
      text: '1 Emprego do sinal indicativo de crase.',
    },
    {
      slug: 'pontuacao',
      name: 'Pontuação',
      subjectName: 'Português',
      examNoticeName: null,
      text: null,
    },
    {
      slug: 'licitacoes',
      name: 'Licitações',
      subjectName: 'Direito Administrativo',
      examNoticeName: null,
      text: null,
    },
  ],
}
