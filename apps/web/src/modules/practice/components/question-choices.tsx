import type { PracticeQuestionResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { cn } from '@repo/ui/lib/utils'
import { formatChoice } from '../utils/format'

interface QuestionChoicesProps {
  question: Pick<PracticeQuestionResponse, 'type' | 'options'>
  selected: string | null | undefined
  correctChoice: string | null | undefined
  disabled: boolean
  onSelect?: (choice: string) => void
}

const trueFalseChoices = ['C', 'E']

export function QuestionChoices({
  question: { type, options },
  selected,
  correctChoice,
  disabled,
  onSelect,
}: QuestionChoicesProps) {
  const isTrueFalse = type === 'TrueFalse'
  const choices = isTrueFalse
    ? trueFalseChoices.map((letter) => ({ letter, text: formatChoice(type, letter) }))
    : options

  function describe(choice: string) {
    if (choice === correctChoice) return '✓ gabarito'
    return choice === selected ? 'sua resposta' : null
  }

  return (
    <fieldset
      aria-label="Alternativas"
      className={cn('grid min-w-0 gap-2', isTrueFalse && 'sm:grid-cols-2')}
    >
      {choices.map(({ letter, text }) => {
        const label = describe(letter)
        const isWrong = !!correctChoice && letter === selected && letter !== correctChoice
        return (
          <Button
            key={letter}
            variant="bare"
            size="bare"
            disabled={disabled}
            onClick={() => onSelect?.(letter)}
            className={cn(
              'min-h-12 gap-3 border border-input px-4 py-3 enabled:hover:bg-muted disabled:opacity-100',
              label && 'border-primary bg-primary-soft text-primary-soft-foreground',
              isWrong && 'border-destructive bg-destructive-soft text-foreground',
              !label && 'disabled:opacity-60',
            )}
          >
            {!isTrueFalse && <span className="w-4 shrink-0 font-semibold">{letter}</span>}{' '}
            <span className={cn('min-w-0 flex-1', isTrueFalse && 'font-medium')}>{text}</span>{' '}
            {label && <span className="shrink-0 animate-stamp text-sm font-medium">{label}</span>}
          </Button>
        )
      })}
    </fieldset>
  )
}
