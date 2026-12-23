import type {
  StudyGoalImpactResponse,
  StudyGoalResponse,
  StudyGoalTopicResponse,
} from '@repo/api-types'

const listFormatter = new Intl.ListFormat('pt-BR')

type NamedGoal = Pick<StudyGoalResponse, 'examNoticeSlug' | 'examNoticeName'>

interface GoalTopics {
  subjects: { topics: Pick<StudyGoalTopicResponse, 'slug' | 'otherExamNoticeSlugs'>[] }[]
}

export function formatImpact({ newTopics, sharedTopics }: StudyGoalImpactResponse): string {
  const added = `${newTopics} ${newTopics === 1 ? 'assunto novo' : 'assuntos novos'}`
  if (sharedTopics === 0) return added
  return `${added}, ${sharedTopics} já ${sharedTopics === 1 ? 'está' : 'estão'} no seu plano`
}

function getBeginning({ examNoticeName }: NamedGoal): string {
  return examNoticeName.split(': ')[0] ?? examNoticeName
}

function getShortName(goal: NamedGoal, studyGoals: NamedGoal[]): string {
  const beginning = getBeginning(goal)
  const isUnique = studyGoals.filter((other) => getBeginning(other) === beginning).length === 1
  return isUnique ? beginning : goal.examNoticeName
}

export function formatServedNotices(slugs: string[], studyGoals: NamedGoal[]): string | null {
  const served = studyGoals.filter(({ examNoticeSlug }) => slugs.includes(examNoticeSlug))
  if (studyGoals.length < 2 || served.length === 0) return null
  return `Serve para ${listFormatter.format(served.map((goal) => getShortName(goal, studyGoals)))}`
}

export function formatSharedTopics({ subjects }: GoalTopics): string | null {
  const topics = subjects.flatMap((subject) => subject.topics)
  const total = new Set(topics.map(({ slug }) => slug)).size
  const shared = new Set(
    topics
      .filter(({ otherExamNoticeSlugs }) => otherExamNoticeSlugs.length > 0)
      .map(({ slug }) => slug),
  ).size
  if (shared === 0) return null
  return `${shared} de ${total} assuntos ${shared === 1 ? 'serve' : 'servem'} para outra prova sua`
}
