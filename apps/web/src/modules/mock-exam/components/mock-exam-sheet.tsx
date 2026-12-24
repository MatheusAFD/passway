import { ConfirmDialog } from '@/common/components/confirm-dialog'
import { PageError } from '@/common/components/page-error'
import type { MockExamResponse } from '@repo/api-types'
import { useNavigate } from '@tanstack/react-router'
import { useRef, useState } from 'react'
import { useDiscardMockExam } from '../hooks/use-discard-mock-exam'
import { useMockExamChoices } from '../hooks/use-mock-exam-choices'
import { useSubmitMockExam } from '../hooks/use-submit-mock-exam'
import { describeSubmission } from '../utils/describe'
import { MockExamQuestion } from './mock-exam-question'
import { MockExamTimer } from './mock-exam-timer'
import { QuestionMap } from './question-map'

interface MockExamSheetProps {
  mockExam: MockExamResponse
  receivedAt: number
}

export function MockExamSheet({ mockExam, receivedAt }: MockExamSheetProps) {
  const navigate = useNavigate()
  const submit = useSubmitMockExam(mockExam.id)
  const discard = useDiscardMockExam()
  const { choices, blankCount, failedCount, isSaving, choose } = useMockExamChoices(mockExam)
  const [position, setPosition] = useState(1)
  const questionRef = useRef<HTMLElement>(null)

  const question = mockExam.questions[position - 1]
  const current = choices[position - 1]

  function finish() {
    submit.mutate(
      { path: { id: mockExam.id } },
      {
        onSuccess: () =>
          navigate({ to: '/mock-exams/$id/result', params: { id: mockExam.id }, replace: true }),
      },
    )
  }

  function goTo(next: number) {
    setPosition(next)
    questionRef.current?.focus({ preventScroll: true })
    questionRef.current?.scrollIntoView()
  }

  if (!question || !current) return <PageError />

  return (
    <MockExamTimer
      name={mockExam.name}
      initialSeconds={mockExam.secondsLeft}
      receivedAt={receivedAt}
      submitStatus={submit.status}
      onSubmit={finish}
    >
      <MockExamQuestion
        ref={questionRef}
        question={question}
        passage={mockExam.passages.find(({ id }) => id === question.passageId)?.text}
        current={current}
        total={mockExam.questions.length}
        isClosed={submit.isPending || submit.isSuccess}
        onChoose={choose}
        onNavigate={goTo}
      />

      <QuestionMap choices={choices} current={position} onSelect={goTo} />

      <div className="flex flex-wrap justify-between gap-2 border-t pt-4">
        <ConfirmDialog
          trigger="Descartar"
          triggerVariant="ghost"
          title="Descartar este simulado?"
          description="As respostas são apagadas e não contam em nada. Não dá para desfazer."
          cancelLabel="Voltar ao simulado"
          confirmLabel="Descartar simulado"
          isPending={discard.isPending}
          error={discard.isError && 'Não deu para descartar. Tente de novo em instantes.'}
          onConfirm={() =>
            discard.mutate(
              { path: { id: mockExam.id } },
              { onSuccess: () => navigate({ to: '/mock-exams' }) },
            )
          }
        />
        <ConfirmDialog
          trigger="Entregar"
          title="Entregar o simulado?"
          description={describeSubmission(blankCount, failedCount)}
          cancelLabel="Voltar ao simulado"
          confirmLabel="Entregar simulado"
          isPending={submit.isPending || isSaving}
          error={submit.isError && 'Não deu para entregar. Tente de novo em instantes.'}
          onConfirm={finish}
        />
      </div>
    </MockExamTimer>
  )
}
