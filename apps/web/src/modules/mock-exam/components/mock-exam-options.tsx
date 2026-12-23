import { PageHeader } from '@/common/components/page-header'
import type { MockExamOptionsResponse, StartMockExamRequest } from '@repo/api-types'
import { Card, CardContent, CardDescription, CardHeader } from '@repo/ui/components/card'
import { useNavigate } from '@tanstack/react-router'
import { useStartMockExam } from '../hooks/use-start-mock-exam'
import { describeFullExam } from '../utils/describe'
import { MockExamOption } from './mock-exam-option'
import { OpenMockExam } from './open-mock-exam'
import { PastMockExams } from './past-mock-exams'
import { ShortExamOptions } from './short-exam-options'

interface MockExamOptionsProps {
  options: MockExamOptionsResponse
}

export function MockExamOptions({ options }: MockExamOptionsProps) {
  const { examNoticeSlug, fullExams, open, past } = options
  const navigate = useNavigate()
  const startMockExam = useStartMockExam()
  const isDisabled = !!open || startMockExam.isPending

  function start(body: StartMockExamRequest) {
    startMockExam.mutate(
      { body },
      {
        onSuccess: ({ id }) => navigate({ to: '/mock-exams/$id', params: { id } }),
      },
    )
  }

  return (
    <div className="space-y-6">
      <PageHeader
        title="Simulados"
        description='O relógio começa em "Começar" e não para, nem com o app fechado. O gabarito aparece depois de entregar.'
      />

      {open && <OpenMockExam mockExam={open} />}
      {startMockExam.isError && (
        <p role="alert" className="text-sm text-destructive">
          Não deu para começar. Tente de novo em instantes.
        </p>
      )}

      <Card>
        <CardHeader>
          <h2 className="font-semibold">Prova inteira</h2>
          <CardDescription>Uma prova que já aconteceu, na ordem original.</CardDescription>
        </CardHeader>
        <CardContent className="pb-1">
          {fullExams.length === 0 ? (
            <p>Ainda não há provas carregadas.</p>
          ) : (
            <ul className="divide-y">
              {fullExams.map((exam) => (
                <MockExamOption
                  key={exam.examNoticeSlug}
                  title={exam.name}
                  tag={exam.isChosen ? 'seu edital' : undefined}
                  details={describeFullExam(exam)}
                  isDisabled={isDisabled}
                  onStart={() => start({ kind: 'FullExam', examNoticeSlug: exam.examNoticeSlug })}
                />
              ))}
            </ul>
          )}
        </CardContent>
      </Card>

      <ShortExamOptions defaultSlug={examNoticeSlug} isDisabled={isDisabled} onStart={start} />

      {past.length > 0 && <PastMockExams mockExams={past} />}
    </div>
  )
}
