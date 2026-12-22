import type { AnswerResultResponse, PracticeQuestionResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { cn } from '@repo/ui/lib/utils'
import { formatChoice } from '../utils/format'

interface QuestionChoicesProps {
  question: PracticeQuestionResponse
  selected: string | undefined
  result: AnswerResultResponse | undefined
  disabled: boolean
  onSelect: (choice: string) => void
}

export function QuestionChoices({
  question,
  selected,
  result,
  disabled,
  onSelect,
}: QuestionChoicesProps) {
  function describe(choice: string) {
    if (!result) return null
    if (choice === result.correctChoice) return '✓ gabarito'
    return choice === selected ? 'sua resposta' : null
  }

  function variantFor(choice: string) {
    return result?.correctChoice === choice ? 'default' : 'outline'
  }

  if (question.type === 'TrueFalse') {
    return (
      <div className="grid gap-3 sm:grid-cols-2">
        {['C', 'E'].map((choice) => (
          <Button
            key={choice}
            size="lg"
            variant={variantFor(choice)}
            disabled={disabled}
            onClick={() => onSelect(choice)}
            className={cn(describe(choice) && 'disabled:opacity-100')}
          >
            {formatChoice(question.type, choice)}
            {describe(choice) && <span className="font-normal">({describe(choice)})</span>}
          </Button>
        ))}
      </div>
    )
  }

  return (
    <div className="grid gap-2">
      {question.options.map(({ letter, text }) => (
        <Button
          key={letter}
          variant={variantFor(letter)}
          disabled={disabled}
          onClick={() => onSelect(letter)}
          className={cn(
            'h-auto justify-start whitespace-normal py-3 text-left',
            describe(letter) && 'disabled:opacity-100',
          )}
        >
          <span className="font-semibold">{letter}</span>{' '}
          <span className="font-normal">{text}</span>
          {describe(letter) && <span className="ml-auto font-normal">({describe(letter)})</span>}
        </Button>
      ))}
    </div>
  )
}
