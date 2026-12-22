import { Button } from '@repo/ui/components/button'

interface QuestionMapProps {
  choices: { position: number; choice: string | null; hasFailed: boolean }[]
  current: number
  onSelect: (position: number) => void
}

export function QuestionMap({ choices, current, onSelect }: QuestionMapProps) {
  function getStatus({ choice, hasFailed }: QuestionMapProps['choices'][number]) {
    if (hasFailed) return { label: 'não foi salva', symbol: '!' }
    return choice === null
      ? { label: 'em branco', symbol: '–' }
      : { label: 'respondida', symbol: '✓' }
  }

  return (
    <nav aria-label="Questões">
      <ul className="grid grid-cols-[repeat(auto-fill,minmax(3.25rem,1fr))] gap-1">
        {choices.map((question) => {
          const { label, symbol } = getStatus(question)
          return (
            <li key={question.position}>
              <Button
                variant={question.position === current ? 'default' : 'outline'}
                size="sm"
                aria-label={`Questão ${question.position}, ${label}`}
                aria-current={question.position === current ? 'step' : undefined}
                onClick={() => onSelect(question.position)}
                className="w-full gap-1 px-1 tabular-nums"
              >
                {question.position} <span aria-hidden>{symbol}</span>
              </Button>
            </li>
          )
        })}
      </ul>
    </nav>
  )
}
