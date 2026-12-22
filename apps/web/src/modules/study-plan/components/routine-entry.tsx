import { Button } from '@repo/ui/components/button'

interface RoutineEntryProps {
  day: string
  time: string
  onRemove: () => void
}

export function RoutineEntry({ day, time, onRemove }: RoutineEntryProps) {
  return (
    <li className="flex items-center justify-between gap-4 py-1 text-sm">
      <span>
        <span className="font-medium">{day}</span> · {time}
      </span>
      <Button
        type="button"
        variant="ghost"
        size="sm"
        aria-label={`Remover ${day}, ${time}`}
        onClick={onRemove}
      >
        Remover
      </Button>
    </li>
  )
}
