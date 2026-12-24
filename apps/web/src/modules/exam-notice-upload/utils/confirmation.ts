import type {
  ConfirmExamNoticeRequest,
  ConfirmedSubjectRequest,
  ConfirmedTopicRequest,
} from '@repo/api-types'
import {
  type ReviewItem,
  type ReviewState,
  type ReviewSubject,
  countSubjectQuestions,
  countUndecided,
  isSubjectContent,
  resolveTopic,
} from './review'
import { buildRules, getMissingRules, isWholeNumber, parseDecimal } from './rules'

const listFormatter = new Intl.ListFormat('pt-BR')

export const TOPIC_NAME_LENGTH = { min: 2, max: 120 }

export function isValidTopicName(name: string): boolean {
  const { length } = name.trim()
  return length >= TOPIC_NAME_LENGTH.min && length <= TOPIC_NAME_LENGTH.max
}

export function hasValidQuestionCount({ questionCount }: ReviewSubject): boolean {
  return isWholeNumber(parseDecimal(questionCount), 0, 500)
}

export function hasValidWeight({ weight }: ReviewSubject): boolean {
  const value = parseDecimal(weight)
  return value !== null && value >= 0.01 && value <= 100
}

function countNamesMissing(subjects: ReviewSubject[]): number {
  return subjects
    .filter(({ isSkipped }) => !isSkipped)
    .flatMap(({ items }) => items.flatMap(({ rows }) => rows))
    .map(resolveTopic)
    .filter((topic) => topic.status === 'new' && !isValidTopicName(topic.name)).length
}

function getMissing({ rules, subjects }: ReviewState): string[] {
  const content = subjects.filter(isSubjectContent)
  const undecided = countUndecided(subjects)
  const names = countNamesMissing(subjects)
  const questions = content.filter((subject) => !hasValidQuestionCount(subject)).length
  const weights = content.filter((subject) => !hasValidWeight(subject)).length
  const countMatters = (total: number) => `${total} ${total === 1 ? 'matéria' : 'matérias'}`

  return [
    undecided > 0 &&
      `decidir ${undecided} ${undecided === 1 ? 'item que ficou' : 'itens que ficaram'} de fora`,
    names > 0 && `o nome de ${names} ${names === 1 ? 'assunto novo' : 'assuntos novos'}`,
    ...getMissingRules(rules),
    questions > 0 && `as questões de ${countMatters(questions)}`,
    weights > 0 && `o peso de ${countMatters(weights)}`,
    questions === 0 && countSubjectQuestions(subjects) === 0 && 'pelo menos uma questão na prova',
  ].filter((label) => typeof label === 'string')
}

export function describeMissing(state: ReviewState): string | null {
  const missing = getMissing(state)
  return missing.length > 0 ? `Falta ${listFormatter.format(missing)}.` : null
}

function toTopics({ rows }: ReviewItem): ConfirmedTopicRequest[] {
  const topics = rows.flatMap((row): ConfirmedTopicRequest[] => {
    const topic = resolveTopic(row)
    switch (topic.status) {
      case 'same':
        return [{ match: 'Same', slug: topic.slug, name: null }]
      case 'similar':
        return [{ match: 'Similar', slug: topic.slug, name: topic.name.trim() }]
      case 'new':
        return [{ match: 'New', slug: null, name: topic.name.trim() }]
      default:
        return []
    }
  })

  return [...new Map(topics.map((topic) => [JSON.stringify(topic), topic])).values()]
}

function toSubject(subject: ReviewSubject): ConfirmedSubjectRequest {
  const isContent = isSubjectContent(subject)

  return {
    id: subject.id,
    questionCount: isContent ? Number(subject.questionCount) : 0,
    isQuestionCountEstimated: subject.isQuestionCountEstimated,
    weight: hasValidWeight(subject) ? Number(subject.weight.replace(',', '.')) : 1,
    items: subject.items.map((item) => {
      const topics = subject.isSkipped ? [] : toTopics(item)
      return { id: item.id, isNotContent: topics.length === 0, topics }
    }),
  }
}

export function buildConfirmation(
  reviewId: string,
  state: ReviewState,
): ConfirmExamNoticeRequest | null {
  const rules = buildRules(state.rules)
  if (!rules || describeMissing(state)) return null

  return { reviewId, rules, subjects: state.subjects.map(toSubject) }
}
