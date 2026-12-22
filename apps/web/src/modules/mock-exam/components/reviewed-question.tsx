import { QuestionBody } from '@/modules/practice/components/question-body'
import { QuestionChoices } from '@/modules/practice/components/question-choices'
import type { MockExamQuestionResultResponse } from '@repo/api-types'
import { Card, CardContent, CardHeader } from '@repo/ui/components/card'

const outcomeLabels = {
  Correct: '✓ Você acertou',
  Wrong: '✗ Você errou',
  Blank: '– Você deixou em branco',
  Voided: 'Anulada: todos ganham o ponto',
}

interface ReviewedQuestionProps {
  question: MockExamQuestionResultResponse
  passage: string | undefined
}

export function ReviewedQuestion({ question, passage }: ReviewedQuestionProps) {
  const { position, outcome } = question

  return (
    <article aria-label={`Questão ${position}`}>
      <Card>
        <CardHeader className="text-sm text-muted-foreground">
          <p className="font-medium text-foreground">{`Questão ${position} · ${outcomeLabels[outcome]}`}</p>
          <p>{`${question.subjectName} › ${question.topicName}`}</p>
          <p>
            {`${question.board} · ${question.organization} · ${question.year} · `}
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
            passage={passage}
            command={question.command}
            statement={question.statement}
          />
          {outcome !== 'Voided' && (
            <QuestionChoices
              question={question}
              selected={question.choice}
              correctChoice={question.correctChoice}
              disabled
            />
          )}
        </CardContent>
      </Card>
    </article>
  )
}
