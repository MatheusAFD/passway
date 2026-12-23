import { Button } from '@repo/ui/components/button'
import { X } from '@repo/ui/components/icons'
import type { groupRoutineTimes } from '../utils/routine-groups'

interface RoutineTimesProps {
  groups: ReturnType<typeof groupRoutineTimes>
  onRemove: (index: number) => void
}

export function RoutineTimes({ groups, onRemove }: RoutineTimesProps) {
  return (
    <ul className="divide-y border-y text-sm">
      {groups.map(({ day, times }) => (
        <li key={day} className="flex flex-wrap items-center gap-x-4 gap-y-1 py-2">
          <span className="w-28 shrink-0 font-medium">{day}</span>
          <ul className="flex flex-1 flex-wrap gap-2">
            {times.map(({ index, label }) => (
              <li key={index} className="flex items-center rounded-lg bg-muted pl-3 tabular-nums">
                {label}
                <Button
                  variant="ghost"
                  size="icon"
                  aria-label={`Remover ${day}, ${label}`}
                  onClick={() => onRemove(index)}
                  className="size-9 text-muted-foreground"
                >
                  <X aria-hidden="true" className="size-3.5" />
                </Button>
              </li>
            ))}
          </ul>
        </li>
      ))}
    </ul>
  )
}
