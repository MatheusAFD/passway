import { BackLink } from '@/common/components/back-link'
import { PageHeader } from '@/common/components/page-header'
import { StudyGoalActions } from '@/modules/study-goal/components/study-goal-actions'
import type { ExamNoticeDetailResponse } from '@repo/api-types'
import { Card } from '@repo/ui/components/card'
import { SubjectSection } from './subject-section'

interface ExamNoticeDetailProps {
  examNotice: ExamNoticeDetailResponse
}

export function ExamNoticeDetail({ examNotice }: ExamNoticeDetailProps) {
  const { name, organization, board, year, subjects } = examNotice

  return (
    <div className="space-y-6">
      <div className="space-y-3">
        <BackLink to="/exam-notices">Todos os editais</BackLink>
        <PageHeader title={name} description={`${organization} · ${board} · ${year}`} />
      </div>

      <StudyGoalActions examNotice={examNotice} />

      <div className="space-y-3">
        <h2 className="font-semibold">O que cai na prova</h2>
        <Card className="divide-y overflow-hidden">
          {subjects.map((subject) => (
            <SubjectSection key={subject.name} subject={subject} />
          ))}
        </Card>
      </div>
    </div>
  )
}
