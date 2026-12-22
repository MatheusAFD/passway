import { useSubmitAnswer } from '@/services/http/practice/use-practice-service'
import type { PracticeQuestionResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { Card, CardContent, CardHeader } from '@repo/ui/components/card'
import { useEffect, useRef } from 'react'
import { formatChoice } from '../utils/format'
import { QuestionChoices } from './question-choices'

interface QuestionCardProps {
  question: PracticeQuestionResponse
  focusOnMount: boolean
  onNext: () => void
}

export function QuestionCard({ question, focusOnMount, onNext }: QuestionCardProps) {
  const submitAnswer = useSubmitAnswer()
  const cardRef = useRef<HTMLElement>(null)
  const nextRef = useRef<HTMLButtonElement>(null)
  const result = submitAnswer.data

  useEffect(() => {
    if (focusOnMount) cardRef.current?.focus()
  }, [focusOnMount])

  useEffect(() => {
    if (result) nextRef.current?.focus()
  }, [result])

  return (
    <article
      ref={cardRef}
      tabIndex={-1}
      aria-label={`Questão ${question.number}`}
      className="outline-none"
    >
      <Card>
        <CardHeader className="text-sm text-muted-foreground">
          <p>{`${question.subjectName} › ${question.topicName}`}</p>
          <p>
            {`${question.board} · ${question.organization} · ${question.position} · ${question.year} · `}
            <a
              href={question.sourceUrl}
              target="_blank"
              rel="noreferrer"
              className="underline underline-offset-4"
            >
              questão {question.number}
            </a>
          </p>
        </CardHeader>
        <CardContent className="space-y-5 leading-relaxed">
          {question.passage && (
            <details open className="rounded-md bg-muted p-4 text-sm">
              <summary className="cursor-pointer font-medium">Texto de apoio</summary>
              <p className="mt-3 whitespace-pre-line">{question.passage}</p>
            </details>
          )}
          {question.command && <p className="text-muted-foreground">{question.command}</p>}
          <p className="whitespace-pre-line text-lg">{question.statement}</p>

          <QuestionChoices
            question={question}
            selected={submitAnswer.variables?.choice}
            result={result}
            disabled={submitAnswer.isPending || !!result}
            onSelect={(choice) => submitAnswer.mutate({ questionId: question.id, choice })}
          />

          {submitAnswer.isError && (
            <p role="alert" className="text-sm text-destructive">
              Não deu para salvar sua resposta. Tente de novo em instantes.
            </p>
          )}

          <div className="flex flex-wrap items-center justify-between gap-3 border-t pt-4">
            <output>
              {result &&
                `${result.isCorrect ? 'Isso!' : 'Não foi dessa vez.'} O gabarito é ${formatChoice(question.type, result.correctChoice)}.`}
            </output>
            {result ? (
              <Button ref={nextRef} onClick={onNext}>
                Próxima
              </Button>
            ) : (
              <Button variant="ghost" disabled={submitAnswer.isPending} onClick={onNext}>
                Pular
              </Button>
            )}
          </div>
        </CardContent>
      </Card>
    </article>
  )
}
