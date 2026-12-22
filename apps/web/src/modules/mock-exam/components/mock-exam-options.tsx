import { formatQuestionCount } from '@/common/utils/format'
import type { MockExamOptionsResponse, StartMockExamRequest } from '@repo/api-types'
import { Card, CardContent, CardDescription, CardHeader } from '@repo/ui/components/card'
import { useNavigate } from '@tanstack/react-router'
import { useStartMockExam } from '../hooks/use-start-mock-exam'
import { describeFullExam, describeShortExam } from '../utils/describe'
import { formatPenalty } from '../utils/format'
import { MockExamOption } from './mock-exam-option'
import { OpenMockExam } from './open-mock-exam'
import { PastMockExams } from './past-mock-exams'

interface MockExamOptionsProps {
  options: MockExamOptionsResponse
}

export function MockExamOptions({ options }: MockExamOptionsProps) {
  const { board, wrongAnswerPenalty, fullExams, shortExams, open, past } = options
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
      <header className="space-y-1">
        <h1 className="text-2xl font-semibold">Simulado</h1>
        <p className="text-sm text-muted-foreground">
          O relógio começa em "Começar" e não para, nem com o app fechado. O gabarito aparece depois
          de entregar.
        </p>
      </header>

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
        <CardContent>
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

      <Card>
        <CardHeader>
          <h2 className="font-semibold">Simulado curto</h2>
          <CardDescription>
            {`Questões sorteadas na proporção do seu edital, no mesmo ritmo da prova. Questão ${formatPenalty(wrongAnswerPenalty)}.`}
          </CardDescription>
        </CardHeader>
        <CardContent>
          {shortExams.length === 0 ? (
            <p>{`Ainda não há questões da banca ${board} para o seu edital.`}</p>
          ) : (
            <ul className="divide-y">
              {shortExams.map((exam) => (
                <MockExamOption
                  key={exam.questionCount}
                  title={formatQuestionCount(exam.questionCount)}
                  details={describeShortExam(exam)}
                  isDisabled={isDisabled}
                  onStart={() => start({ kind: 'ShortExam', questionCount: exam.questionCount })}
                />
              ))}
            </ul>
          )}
        </CardContent>
      </Card>

      {past.length > 0 && <PastMockExams mockExams={past} />}
    </div>
  )
}
