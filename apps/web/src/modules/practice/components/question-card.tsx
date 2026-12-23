import { TutorPanel } from '@/modules/tutor/components/tutor-panel'
import type { PracticeQuestionResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { Card, CardContent, CardHeader } from '@repo/ui/components/card'
import { DisclosureContent } from '@repo/ui/components/disclosure'
import { useEffect, useRef, useState } from 'react'
import type { useSubmitAnswer } from '../hooks/use-submit-answer'
import { formatChoice } from '../utils/format'
import { QuestionBody } from './question-body'
import { QuestionChoices } from './question-choices'

interface QuestionCardProps {
  question: PracticeQuestionResponse
  submitAnswer: Pick<
    ReturnType<typeof useSubmitAnswer>,
    'data' | 'variables' | 'isPending' | 'isError' | 'mutate'
  >
  focusOnMount: boolean
  canSkip?: boolean
  nextLabel?: string
  onNext: () => void
}

export function QuestionCard({
  question,
  submitAnswer,
  focusOnMount,
  canSkip = true,
  nextLabel = 'Próxima',
  onNext,
}: QuestionCardProps) {
  const cardRef = useRef<HTMLElement>(null)
  const nextRef = useRef<HTMLButtonElement>(null)
  const [isTutorOpen, setIsTutorOpen] = useState(false)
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
          <QuestionBody
            passage={question.passage}
            command={question.command}
            statement={question.statement}
          />

          <QuestionChoices
            question={question}
            selected={result && submitAnswer.variables?.body.choice}
            correctChoice={result?.correctChoice}
            disabled={submitAnswer.isPending || !!result}
            onSelect={(choice) =>
              submitAnswer.mutate({ body: { questionId: question.id, choice } })
            }
          />

          {submitAnswer.isError && (
            <p role="alert" className="text-sm text-destructive">
              Não deu para salvar sua resposta. Tente de novo em instantes.
            </p>
          )}

          <div className="flex flex-wrap items-center justify-between gap-3 border-t pt-4">
            <output>
              {result && (
                <span className="block animate-rise">
                  {`${result.isCorrect ? 'Isso!' : 'Não foi dessa vez.'} O gabarito é ${formatChoice(question.type, result.correctChoice)}.`}
                </span>
              )}
            </output>
            {result ? (
              <div className="flex gap-2">
                {!isTutorOpen && (
                  <Button variant="outline" onClick={() => setIsTutorOpen(true)}>
                    Tirar dúvida
                  </Button>
                )}
                <Button ref={nextRef} onClick={onNext}>
                  {nextLabel}
                </Button>
              </div>
            ) : (
              canSkip && (
                <Button variant="ghost" disabled={submitAnswer.isPending} onClick={onNext}>
                  Pular
                </Button>
              )
            )}
          </div>

          {result && (
            <DisclosureContent isOpen={isTutorOpen}>
              <TutorPanel questionId={question.id} isCorrect={result.isCorrect} />
            </DisclosureContent>
          )}
        </CardContent>
      </Card>
    </article>
  )
}
