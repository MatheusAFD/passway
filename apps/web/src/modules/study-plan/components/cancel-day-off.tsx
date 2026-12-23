import { Button } from '@repo/ui/components/button'
import type { ComponentProps } from 'react'
import { useSetDayOff } from '../hooks/use-set-day-off'
import { formatDayHeading } from '../utils/format'

interface CancelDayOffProps extends Pick<ComponentProps<typeof Button>, 'variant' | 'className'> {
  date: string
  today: string
}

export function CancelDayOff({ date, today, ...buttonProps }: CancelDayOffProps) {
  const setDayOff = useSetDayOff()

  return (
    <>
      <Button
        size="sm"
        {...buttonProps}
        aria-label={`Desfazer folga: ${formatDayHeading(date, today)}`}
        disabled={setDayOff.isPending}
        onClick={() => setDayOff.mutate({ date, isDayOff: false })}
      >
        Desfazer folga
      </Button>
      {setDayOff.isError && (
        <span role="alert" className="text-sm text-destructive">
          Não deu para salvar. Tente de novo.
        </span>
      )}
    </>
  )
}
