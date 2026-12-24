import type {
  NoticeReviewItemResponse,
  NoticeReviewResponse,
  NoticeReviewSubjectResponse,
  NoticeReviewTopicResponse,
  TopicMatchKind,
} from '@repo/api-types'
import { type RulesForm, toRulesForm } from './rules'

export type TopicChoice =
  | { kind: 'undecided' }
  | { kind: 'suggestion' }
  | { kind: 'new' }
  | { kind: 'not-content' }
  | { kind: 'known'; slug: string }

export interface ReviewRow {
  key: string
  suggestion: NoticeReviewTopicResponse | null
  choice: TopicChoice
  previousChoice: TopicChoice
  name: string
}

export interface ReviewItem {
  id: string
  text: string
  rows: ReviewRow[]
}

export interface ReviewSubject {
  id: string
  name: string
  isConditionUnclear: boolean
  isSkipped: boolean
  questionCount: string
  isQuestionCountEstimated: boolean
  weight: string
  items: ReviewItem[]
}

export interface ReviewState {
  rules: RulesForm
  subjects: ReviewSubject[]
}

export type ReviewAction =
  | { type: 'choose'; rowKey: string; choice: TopicChoice; knownName: string }
  | { type: 'undo'; rowKey: string }
  | { type: 'rename'; rowKey: string; name: string }
  | { type: 'skip-subject'; subjectId: string; isSkipped: boolean }
  | { type: 'set-questions'; subjectId: string; value: string }
  | { type: 'set-weight'; subjectId: string; value: string }
  | { type: 'set-rule'; field: Exclude<keyof RulesForm, 'objective'>; value: string }
  | { type: 'set-objective'; value: NonNullable<RulesForm['objective']> }

export type ResolvedTopic =
  | { status: 'undecided' }
  | { status: 'not-content' }
  | { status: 'same'; slug: string | null }
  | { status: 'similar'; slug: string | null; name: string }
  | { status: 'new'; name: string }

export type RowGroup = 'left-out' | TopicMatchKind

function toItem({ id, text, topics }: NoticeReviewItemResponse): ReviewItem {
  const rows: ReviewRow[] = topics.map((topic, index) => ({
    key: `${id}:${index}`,
    suggestion: topic,
    choice: { kind: 'suggestion' },
    previousChoice: { kind: 'suggestion' },
    name: topic.name ?? '',
  }))
  if (rows.length > 0) return { id, text, rows }

  return {
    id,
    text,
    rows: [
      {
        key: `${id}:0`,
        suggestion: null,
        choice: { kind: 'undecided' },
        previousChoice: { kind: 'undecided' },
        name: '',
      },
    ],
  }
}

function toSubject(subject: NoticeReviewSubjectResponse): ReviewSubject {
  return {
    id: subject.id,
    name: subject.name,
    isConditionUnclear: subject.isConditionUnclear,
    isSkipped: false,
    questionCount: subject.questionCount === null ? '' : String(subject.questionCount),
    isQuestionCountEstimated: subject.isQuestionCountEstimated,
    weight: String(subject.weight).replace('.', ','),
    items: subject.items.map(toItem),
  }
}

export function buildReviewState({ rules, subjects }: NoticeReviewResponse): ReviewState {
  return { rules: toRulesForm(rules), subjects: subjects.map(toSubject) }
}

export function getChoiceValue({ choice }: ReviewRow): string {
  if (choice.kind === 'undecided') return ''
  return choice.kind === 'known' ? `known:${choice.slug}` : choice.kind
}

export function parseChoice(
  value: string,
  suggestion: NoticeReviewTopicResponse | null,
): TopicChoice {
  if (value === 'suggestion' || value === 'new' || value === 'not-content') return { kind: value }
  if (!value.startsWith('known:')) return { kind: 'undecided' }

  const slug = value.slice('known:'.length)
  const isSuggested = suggestion?.match === 'Same' && suggestion.slug === slug
  return isSuggested ? { kind: 'suggestion' } : { kind: 'known', slug }
}

export function resolveTopic({ choice, suggestion, name }: ReviewRow): ResolvedTopic {
  if (choice.kind === 'undecided' || choice.kind === 'not-content') return { status: choice.kind }
  if (choice.kind === 'known') return { status: 'same', slug: choice.slug }
  if (choice.kind === 'new' || !suggestion) return { status: 'new', name }
  if (suggestion.match === 'Same') return { status: 'same', slug: suggestion.slug }
  if (suggestion.match === 'Similar') {
    return { status: 'similar', slug: suggestion.slug, name }
  }
  return { status: 'new', name }
}

export function isSubjectContent({ isSkipped, items }: ReviewSubject): boolean {
  return (
    !isSkipped && items.some(({ rows }) => rows.some(({ choice }) => choice.kind !== 'not-content'))
  )
}

export function countSubjectQuestions(subjects: ReviewSubject[]): number {
  return subjects
    .filter(isSubjectContent)
    .reduce((total, { questionCount }) => total + (Number(questionCount) || 0), 0)
}

function isInGroup({ suggestion }: ReviewRow, group: RowGroup): boolean {
  if (group === 'left-out') return !suggestion
  return suggestion?.match === group
}

export function groupRows(subjects: ReviewSubject[], group: RowGroup) {
  return subjects.flatMap((subject) => {
    const entries = subject.items.flatMap((item) =>
      item.rows.filter((row) => isInGroup(row, group)).map((row) => ({ item, row })),
    )
    return entries.length > 0 ? [{ subject, entries }] : []
  })
}

export function countUndecided(subjects: ReviewSubject[]): number {
  return subjects
    .filter(({ isSkipped }) => !isSkipped)
    .flatMap(({ items }) => items)
    .filter(({ rows }) => rows.some(({ choice }) => choice.kind === 'undecided')).length
}

export function formatSummary(subjects: ReviewSubject[]): string {
  const totals = { same: 0, similar: 0, new: 0, undecided: 0, 'not-content': 0 }
  for (const { isSkipped, items } of subjects) {
    for (const row of items.flatMap(({ rows }) => rows)) {
      totals[isSkipped ? 'not-content' : resolveTopic(row).status]++
    }
  }

  const describe = (total: number, one: string, many: string) =>
    total > 0 && `${total} ${total === 1 ? one : many}`

  return [
    describe(totals.same, 'igual', 'iguais'),
    describe(totals.similar, 'parecido', 'parecidos'),
    describe(totals.new, 'novo', 'novos'),
    describe(totals.undecided, 'ficou de fora', 'ficaram de fora'),
    describe(totals['not-content'], 'não é conteúdo', 'não são conteúdo'),
  ]
    .filter(Boolean)
    .join(', ')
}

function changeRow(
  state: ReviewState,
  rowKey: string,
  change: (row: ReviewRow) => ReviewRow,
): ReviewState {
  return {
    ...state,
    subjects: state.subjects.map((subject) => {
      if (!subject.items.some(({ rows }) => rows.some(({ key }) => key === rowKey))) return subject
      return {
        ...subject,
        items: subject.items.map((item) => {
          if (!item.rows.some(({ key }) => key === rowKey)) return item
          return { ...item, rows: item.rows.map((row) => (row.key === rowKey ? change(row) : row)) }
        }),
      }
    }),
  }
}

function changeSubject(
  state: ReviewState,
  subjectId: string,
  change: Partial<ReviewSubject>,
): ReviewState {
  return {
    ...state,
    subjects: state.subjects.map((subject) =>
      subject.id === subjectId ? { ...subject, ...change } : subject,
    ),
  }
}

export function reviewReducer(state: ReviewState, action: ReviewAction): ReviewState {
  switch (action.type) {
    case 'choose':
      return changeRow(state, action.rowKey, (row) => ({
        ...row,
        choice: action.choice,
        previousChoice: row.choice.kind === 'not-content' ? row.previousChoice : row.choice,
        name: action.choice.kind === 'new' && !row.name ? action.knownName : row.name,
      }))
    case 'undo':
      return changeRow(state, action.rowKey, (row) => ({ ...row, choice: row.previousChoice }))
    case 'rename':
      return changeRow(state, action.rowKey, (row) => ({ ...row, name: action.name }))
    case 'skip-subject':
      return changeSubject(state, action.subjectId, { isSkipped: action.isSkipped })
    case 'set-questions':
      return changeSubject(state, action.subjectId, {
        questionCount: action.value,
        isQuestionCountEstimated: false,
      })
    case 'set-weight':
      return changeSubject(state, action.subjectId, { weight: action.value })
    case 'set-rule':
      return { ...state, rules: { ...state.rules, [action.field]: action.value } }
    case 'set-objective':
      return { ...state, rules: { ...state.rules, objective: action.value } }
  }
}
