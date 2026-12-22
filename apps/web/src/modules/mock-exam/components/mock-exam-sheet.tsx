import { QuestionBody } from '@/modules/practice/components/question-body'
import { QuestionChoices } from '@/modules/practice/components/question-choices'
import {
  useDiscardMockExam,
  useSubmitMockExam,
} from '@/services/http/mock-exam/use-mock-exam-service'
import type { MockExamResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { Card, CardContent, CardHeader } from '@repo/ui/components/card'
import { useNavigate } from '@tanstack/react-router'
import { useEffect, useRef, useState } from 'react'
import { useMockExamChoices } from '../hooks/use-mock-exam-choices'
import { useSecondsLeft } from '../hooks/use-seconds-left'
import { FINAL_SECONDS, formatQuestionCount, formatTimeLeft } from '../utils/format'
import { ConfirmDialog } from './confirm-dialog'
import { QuestionMap } from './question-map'

interface MockExamSheetProps {
  mockExam: MockExamResponse
  receivedAt: number
}

export function MockExamSheet({ mockExam, receivedAt }: MockExamSheetProps) {
  const navigate = useNavigate()
  const submit = useSubmitMockExam(mockExam.id)
  const discard = useDiscardMockExam(mockExam.id)
  const { choices, blankCount, failedCount, choose } = useMockExamChoices(mockExam)
  const secondsLeft = useSecondsLeft(mockExam.secondsLeft, receivedAt)
  const [position, setPosition] = useState(1)
  const cardRef = useRef<HTMLElement>(null)

  const total = mockExam.questions.length
  const question = mockExam.questions[position - 1]
  const { choice, hasFailed } = choices[position - 1]
  const passage = mockExam.passages.find(({ id }) => id === question.passageId)?.text
  const isTimeOver = secondsLeft === 0
  const isClosed = isTimeOver || submit.isPending || submit.isSuccess

  function finish() {
    submit.mutate(undefined, {
      onSuccess: () =>
        navigate({ to: '/mock-exams/$id/result', params: { id: mockExam.id }, replace: true }),
    })
  }

  function goTo(next: number) {
    setPosition(next)
    cardRef.current?.focus({ preventScroll: true })
    cardRef.current?.scrollIntoView()
  }

  // biome-ignore lint/correctness/useExhaustiveDependencies: must run once, when the time runs out
  useEffect(() => {
    if (isTimeOver && !submit.isPending && !submit.isSuccess) finish()
  }, [isTimeOver])

  if (isTimeOver) {
    return (
      <div aria-live="polite" className="flex flex-col items-center gap-4 py-24 text-center">
        <h1 className="text-2xl font-semibold">O tempo acabou</h1>
        <p className="max-w-md text-muted-foreground">
          {submit.isError
            ? 'Não deu para entregar agora. As respostas salvas não se perdem.'
            : 'Entregando o que você marcou.'}
        </p>
        {submit.isError && <Button onClick={finish}>Tentar de novo</Button>}
      </div>
    )
  }

  return (
    <div className="space-y-4">
      <header className="sticky top-0 z-10 border-b bg-muted py-3">
        <div className="flex items-center justify-between gap-4">
          <h1 className="truncate font-semibold">{mockExam.name}</h1>
          <p role="timer" className="shrink-0 font-medium tabular-nums">
            {formatTimeLeft(secondsLeft)}
          </p>
        </div>
        <output className="block text-sm font-medium empty:hidden">
          {secondsLeft <= FINAL_SECONDS && 'Reta final: menos de 10 minutos.'}
        </output>
      </header>

      <article
        ref={cardRef}
        tabIndex={-1}
        aria-label={`Questão ${position} de ${total}`}
        className="scroll-mt-20 outline-none"
      >
        <Card>
          <CardHeader className="text-sm text-muted-foreground">
            <p>{`Questão ${position} de ${total} · ${question.subjectName}`}</p>
          </CardHeader>
          <CardContent className="space-y-5 leading-relaxed">
            <QuestionBody
              passage={passage}
              command={question.command}
              statement={question.statement}
            />
            <QuestionChoices
              question={question}
              selected={choice}
              correctChoice={undefined}
              disabled={isClosed}
              onSelect={(selected) => choose(position, selected)}
            />
            {hasFailed && (
              <div role="alert" className="flex flex-wrap items-center gap-3 text-sm">
                <p className="text-destructive">Esta resposta não foi salva.</p>
                <Button variant="outline" size="sm" onClick={() => choose(position, choice)}>
                  Salvar de novo
                </Button>
              </div>
            )}
            <div className="flex flex-wrap items-center justify-between gap-3 border-t pt-4">
              <div className="flex gap-2">
                <Button
                  variant="outline"
                  disabled={position === 1}
                  onClick={() => goTo(position - 1)}
                >
                  Anterior
                </Button>
                <Button
                  variant="outline"
                  disabled={position === total}
                  onClick={() => goTo(position + 1)}
                >
                  Próxima
                </Button>
              </div>
              <Button
                variant="ghost"
                disabled={choice === null || isClosed}
                onClick={() => choose(position, null)}
              >
                Limpar resposta
              </Button>
            </div>
          </CardContent>
        </Card>
      </article>

      <QuestionMap choices={choices} current={position} onSelect={goTo} />

      <div className="flex flex-wrap justify-between gap-2 border-t pt-4">
        <ConfirmDialog
          trigger="Descartar"
          triggerVariant="ghost"
          title="Descartar este simulado?"
          description="As respostas são apagadas e não contam em nada. Não dá para desfazer."
          confirmLabel="Descartar simulado"
          isPending={discard.isPending}
          error={discard.isError && 'Não deu para descartar. Tente de novo em instantes.'}
          onConfirm={() =>
            discard.mutate(undefined, { onSuccess: () => navigate({ to: '/mock-exams' }) })
          }
        />
        <ConfirmDialog
          trigger="Entregar"
          title="Entregar o simulado?"
          description={describeSubmission(blankCount, failedCount)}
          confirmLabel="Entregar simulado"
          isPending={submit.isPending}
          error={submit.isError && 'Não deu para entregar. Tente de novo em instantes.'}
          onConfirm={finish}
        />
      </div>
    </div>
  )
}

function describeSubmission(blankCount: number, failedCount: number): string {
  const blank =
    blankCount === 0
      ? 'Você respondeu tudo.'
      : `Você deixou ${formatQuestionCount(blankCount)} em branco.`
  const failed =
    failedCount === 0
      ? ''
      : ` ${formatQuestionCount(failedCount)} sem salvar: volte e salve de novo.`
  return `${blank}${failed} Depois de entregar, não dá para mudar.`
}
