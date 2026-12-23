import { formatMoment } from '@/common/utils/format'
import { places } from '@/common/utils/places'
import { formatDayHeading, formatTimeRange } from '@/modules/study-plan/utils/format'
import { describeSessionTitle } from '@/modules/study-plan/utils/sessions'
import {
  ensureStudyWeekOptions,
  getAssistantTurnsOptions,
  getPracticeProgressOptions,
  listAssistantConversationsOptions,
  listExamNoticesOptions,
  listStudyGoalsOptions,
} from '@repo/api-types/react-query'
import {
  BookOpen,
  CalendarDays,
  FileText,
  History,
  type LucideIcon,
  MessageCircle,
  Timer,
} from '@repo/ui/components/icons'
import { useQuery } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { formatMessageCount } from '../utils/format'
import { matchesSearch } from '../utils/matches-search'
import { suggestions } from '../utils/suggestions'

export interface SearchEntry {
  id: string
  title: string
  detail?: string
  icon: LucideIcon
  onChoose: () => void
}

export interface SearchGroup {
  name: string
  entries: SearchEntry[]
}

interface UseSearchGroupsParams {
  query: string
  onAsk: (message: string) => void
  onLeave: () => void
}

const MAX_ENTRIES_PER_GROUP = 5

export function useSearchGroups({ query, onAsk, onLeave }: UseSearchGroupsParams): SearchGroup[] {
  const navigate = useNavigate()
  const { data: studyGoals } = useQuery(listStudyGoalsOptions())
  const hasStudyGoal = !!studyGoals?.length
  const { data: turns } = useQuery(getAssistantTurnsOptions())
  const { data: conversations = [] } = useQuery({
    ...listAssistantConversationsOptions(),
    staleTime: 0,
  })
  const { data: examNotices = [] } = useQuery(listExamNoticesOptions())
  const { data: progress } = useQuery({ ...getPracticeProgressOptions(), enabled: hasStudyGoal })
  const { data: week } = useQuery({ ...ensureStudyWeekOptions(), enabled: hasStudyGoal })

  function leaveWith(go: () => void) {
    return () => {
      onLeave()
      go()
    }
  }

  const now = new Date()
  const earlier: SearchEntry[] = conversations.map(
    ({ id, opening, messageCount, lastAskedAt }) => ({
      id: `conversation-${id}`,
      title: opening,
      detail: `${formatMoment(lastAskedAt, now)} · ${formatMessageCount(messageCount)}`,
      icon: History,
      onChoose: leaveWith(() => navigate({ to: '/assistant/$id', params: { id } })),
    }),
  )
  const opening = turns?.[0]?.message
  const current: SearchEntry = {
    id: 'current-conversation',
    title: opening ? 'Continuar a conversa' : 'Abrir o assistente',
    detail: opening ?? 'Converse sobre a prova, o plano ou a matéria',
    icon: MessageCircle,
    onChoose: leaveWith(() => navigate({ to: '/assistant' })),
  }

  if (!query) {
    return [
      { name: 'Assistente', entries: [current] },
      {
        name: 'Pergunte ao assistente',
        entries: suggestions.map((message) => ({
          id: `suggestion-${message}`,
          title: message,
          icon: MessageCircle,
          onChoose: () => onAsk(message),
        })),
      },
      { name: 'Conversas anteriores', entries: earlier },
    ].filter(({ entries }) => entries.length > 0)
  }

  const pages: SearchEntry[] = [
    ...places.map(({ to, name, icon }) => ({
      id: `page-${to}`,
      title: name,
      icon,
      onChoose: leaveWith(() => navigate({ to })),
    })),
    {
      id: 'page-routine',
      title: 'Rotina',
      detail: 'Seus horários de estudo',
      icon: Timer,
      onChoose: leaveWith(() => navigate({ to: '/study-plan/routine' })),
    },
    {
      id: 'page-ai-accounts',
      title: 'Conectar IA',
      detail: 'Claude ou ChatGPT',
      icon: MessageCircle,
      onChoose: leaveWith(() => navigate({ to: '/ai-accounts' })),
    },
  ]
  const topics: SearchEntry[] = (progress?.subjects ?? []).flatMap((subject) =>
    subject.topics
      .filter(({ available }) => available > 0)
      .map(({ slug, name }) => ({
        id: `topic-${slug}`,
        title: name,
        detail: subject.name,
        icon: BookOpen,
        onChoose: leaveWith(() => navigate({ to: '/practice/questions', search: { topic: slug } })),
      })),
  )
  const sessions: SearchEntry[] = (week?.sessions ?? []).map((session) => ({
    id: `session-${session.id}`,
    title: describeSessionTitle(session),
    detail: [
      formatDayHeading(session.date, week?.today ?? session.date),
      formatTimeRange(session.startsAt, session.endsAt),
      session.isCompleted && 'concluída',
    ]
      .filter(Boolean)
      .join(' · '),
    icon: CalendarDays,
    onChoose: leaveWith(() =>
      navigate({ to: '/study-plan/sessions/$id', params: { id: session.id } }),
    ),
  }))
  const notices: SearchEntry[] = examNotices.map(({ slug, name, board }) => ({
    id: `exam-notice-${slug}`,
    title: name,
    detail: board,
    icon: FileText,
    onChoose: leaveWith(() => navigate({ to: '/exam-notices/$slug', params: { slug } })),
  }))

  return [
    { name: 'Páginas', entries: pages },
    { name: 'Praticar um assunto', entries: topics },
    { name: 'Sessões da semana', entries: sessions },
    { name: 'Editais', entries: notices },
    { name: 'Conversas', entries: [current, ...earlier] },
  ]
    .map(({ name, entries }) => ({
      name,
      entries: entries
        .filter(({ title, detail }) => matchesSearch(`${title} ${detail ?? ''}`, query))
        .slice(0, MAX_ENTRIES_PER_GROUP),
    }))
    .filter(({ entries }) => entries.length > 0)
}
