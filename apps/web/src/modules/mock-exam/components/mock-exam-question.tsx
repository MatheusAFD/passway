import { QuestionBody } from '@/modules/practice/components/question-body'
import { QuestionChoices } from '@/modules/practice/components/question-choices'
import type { MockExamResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { Card, CardContent, CardHeader } from '@repo/ui/components/card'
import type { Ref } from 'react'
import type { QuestionChoice } from '../hooks/use-mock-exam-choices'

interface MockExamQuestionProps {
  ref: Ref<HTMLElement>
  question: MockExamResponse['questions'][number]
  passage: string | undefined
  current: QuestionChoice
  total: number
  isClosed: boolean
  onChoose: (position: number, choice: string | null) => void
  onNavigate: (position: number) => void
}

export function MockExamQuestion({
  ref,
  question,
  passage,
  current,
  total,
  isClosed,
  onChoose,
  onNavigate,
}: MockExamQuestionProps) {
  const { position, choice, hasFailed } = current

  return (
    <article
      ref={ref}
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
            onSelect={(selected) => onChoose(position, selected)}
          />
          {hasFailed && (
            <div role="alert" className="flex flex-wrap items-center gap-3 text-sm">
              <p className="text-destructive">Esta resposta não foi salva.</p>
              <Button variant="outline" size="sm" onClick={() => onChoose(position, choice)}>
                Salvar de novo
              </Button>
            </div>
          )}
          <div className="flex flex-wrap items-center justify-between gap-3 border-t pt-4">
            <div className="flex gap-2">
              <Button
                variant="outline"
                disabled={position === 1}
                onClick={() => onNavigate(position - 1)}
              >
                Anterior
              </Button>
              <Button
                variant="outline"
                disabled={position === total}
                onClick={() => onNavigate(position + 1)}
              >
                Próxima
              </Button>
            </div>
            <Button
              variant="ghost"
              disabled={choice === null || isClosed}
              onClick={() => onChoose(position, null)}
            >
              Limpar resposta
            </Button>
          </div>
        </CardContent>
      </Card>
    </article>
  )
}
