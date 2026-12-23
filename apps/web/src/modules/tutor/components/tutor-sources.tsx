import type { TutorSource } from '@repo/api-types'
import { Link, type LinkProps } from '@tanstack/react-router'

interface TutorSourcesProps {
  sources: TutorSource[]
  onFollow?: () => void
}

interface SourcePage {
  label: string
  link?: Pick<LinkProps, 'to' | 'search'>
}

export const sourcePages: Record<TutorSource, SourcePage> = {
  ExamNotice: { label: 'Seu edital', link: { to: '/dashboard' } },
  Progress: { label: 'Seu progresso', link: { to: '/practice' } },
  StudyWeek: { label: 'Sua semana', link: { to: '/study-plan' } },
  Questions: {
    label: 'Suas questões',
    link: { to: '/practice/questions', search: { mode: 'Wrong' } },
  },
  MockExams: { label: 'Seus simulados', link: { to: '/mock-exams' } },
  Conversations: { label: 'Conversas anteriores' },
}

export function TutorSources({ sources, onFollow }: TutorSourcesProps) {
  return (
    <p className="flex flex-wrap gap-x-2 text-sm text-muted-foreground">
      <span>Consultou:</span>
      {sources.map((source) => {
        const { label, link } = sourcePages[source]
        if (!link) return <span key={source}>{label}</span>

        return (
          <Link
            key={source}
            {...link}
            className="underline underline-offset-4 hover:text-foreground"
            onClick={onFollow}
          >
            {label}
          </Link>
        )
      })}
    </p>
  )
}
