import { Button } from '@repo/ui/components/button'

interface MockExamOptionProps {
  title: string
  tag?: string
  details: string[]
  isDisabled: boolean
  onStart: () => void
}

export function MockExamOption({ title, tag, details, isDisabled, onStart }: MockExamOptionProps) {
  return (
    <li className="flex flex-col gap-3 py-4 sm:flex-row sm:items-center sm:justify-between">
      <div className="space-y-1">
        <p className="font-medium">
          {title}
          {tag && <span className="font-normal text-muted-foreground"> · {tag}</span>}
        </p>
        {details.map((detail) => (
          <p key={detail} className="text-sm text-muted-foreground">
            {detail}
          </p>
        ))}
      </div>
      <Button
        variant="outline"
        aria-label={`Começar: ${title}`}
        disabled={isDisabled}
        onClick={onStart}
      >
        Começar
      </Button>
    </li>
  )
}
