import type { ConfirmedRulesRequest, NoticeReviewRulesResponse } from '@repo/api-types'

export interface DurationForm {
  hours: string
  minutes: string
}

export interface RulesForm {
  name: string
  organization: string
  board: string
  year: string
  examDate: string
  officialHours: string
  officialMinutes: string
  objective: DurationForm | null
  wrongAnswerPenalty: string
  minimumScore: string
}

const MAX_DURATION_MINUTES = 24 * 60

function toText(value: number | null): string {
  return value === null ? '' : String(value).replace('.', ',')
}

export function parseDecimal(value: string): number | null {
  const text = value.trim()
  if (!text) return null
  return /^\d+([.,]\d+)?$/.test(text) ? Number(text.replace(',', '.')) : Number.NaN
}

export function isWholeNumber(value: number | null, min: number, max: number): value is number {
  return value !== null && Number.isInteger(value) && value >= min && value <= max
}

function parseDuration({ hours, minutes }: DurationForm): number | null {
  const parsedHours = parseDecimal(hours)
  const parsedMinutes = parseDecimal(minutes)
  if (parsedHours === null && parsedMinutes === null) return null
  const total = (parsedHours ?? 0) * 60 + (parsedMinutes ?? 0)
  return isWholeNumber(total, 1, MAX_DURATION_MINUTES) ? total : Number.NaN
}

export function toRulesForm(rules: NoticeReviewRulesResponse): RulesForm {
  const { durationMinutes } = rules

  return {
    name: rules.name ?? '',
    organization: rules.organization ?? '',
    board: rules.board ?? '',
    year: toText(rules.year),
    examDate: rules.examDate ?? '',
    officialHours: durationMinutes === null ? '' : String(Math.floor(durationMinutes / 60)),
    officialMinutes: durationMinutes === null ? '' : String(durationMinutes % 60),
    objective: null,
    wrongAnswerPenalty: toText(rules.wrongAnswerPenalty),
    minimumScore: toText(rules.minimumScore),
  }
}

export function getObjectiveDuration({
  objective,
  officialHours,
  officialMinutes,
}: RulesForm): DurationForm {
  return objective ?? { hours: officialHours, minutes: officialMinutes }
}

function readRules(form: RulesForm) {
  const year = parseDecimal(form.year)
  const official = parseDuration({ hours: form.officialHours, minutes: form.officialMinutes })
  const duration = parseDuration(getObjectiveDuration(form))
  const penalty = parseDecimal(form.wrongAnswerPenalty)
  const minimumScore = parseDecimal(form.minimumScore)
  const hasText = (value: string, max: number) =>
    value.trim().length >= 2 && value.trim().length <= max

  const problems: Partial<Record<keyof RulesForm, string>> = {}

  if (!hasText(form.name, 160)) problems.name = 'o nome da prova'
  if (!hasText(form.organization, 160)) problems.organization = 'o órgão'
  if (!hasText(form.board, 80)) problems.board = 'a banca'
  if (!isWholeNumber(year, 2000, 2100)) problems.year = 'o ano'
  if (Number.isNaN(official) || (duration === null && !form.objective)) {
    problems.officialHours = 'a duração da prova'
  } else if (duration === null || Number.isNaN(duration)) {
    problems.objective = 'o tempo da parte objetiva'
  }
  if (!(penalty !== null && penalty <= 100)) {
    problems.wrongAnswerPenalty = 'o desconto por resposta errada'
  }
  if (!(minimumScore === null || minimumScore <= 1000)) {
    problems.minimumScore = 'uma nota mínima válida'
  }

  return { problems, year, official, duration, penalty, minimumScore }
}

export function getRuleProblems(form: RulesForm) {
  return readRules(form).problems
}

export function getMissingRules(form: RulesForm): string[] {
  return Object.values(getRuleProblems(form))
}

export function buildRules(form: RulesForm): ConfirmedRulesRequest | null {
  const { problems, year, official, duration, penalty, minimumScore } = readRules(form)
  if (Object.keys(problems).length > 0 || year === null || duration === null || penalty === null)
    return null

  return {
    name: form.name.trim(),
    organization: form.organization.trim(),
    board: form.board.trim(),
    year,
    examDate: form.examDate || null,
    durationMinutes: duration,
    officialDurationMinutes: official,
    wrongAnswerPenalty: penalty,
    minimumScore,
  }
}
