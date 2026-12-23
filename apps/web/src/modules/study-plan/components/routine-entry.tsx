import { Button } from '@repo/ui/components/button'

interface RoutineEntryProps {
  day: string
  time: string
  onRemove: () => void
}

export function RoutineEntry({ day, time, onRemove }: RoutineEntryProps) {
  return (
    <li className="flex items-center justify-between gap-4 border-b py-1 text-sm tabular-nums">
      <span>
        <span className="font-medium">{day}</span> · {time}
      </span>
      <Button
        type="button"
        variant="ghost"
        size="sm"
        className="-mr-3 text-muted-foreground"
        aria-label={`Remover ${day}, ${time}`}
        onClick={onRemove}
      >
        Remover
      </Button>
    </li>
  )
}
