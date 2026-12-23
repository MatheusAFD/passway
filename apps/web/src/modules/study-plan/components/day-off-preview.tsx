import type { DayOffPreviewResponse } from '@repo/api-types'
import { describeDayOff } from '../utils/day-off'
import { formatDayHeading } from '../utils/format'

interface DayOffPreviewProps {
  preview: DayOffPreviewResponse
  today: string
}

export function DayOffPreview({ preview, today }: DayOffPreviewProps) {
  const { moved, dropped } = describeDayOff(preview, today)

  if (moved.length === 0 && dropped.length === 0) {
    return <p className="text-sm">O resto da semana continua igual.</p>
  }

  return (
    <div className="max-h-[50dvh] space-y-4 overflow-y-auto text-sm">
      {moved.length > 0 && (
        <div className="space-y-1.5">
          <h3 className="font-medium">Vai para outro dia</h3>
          <ul className="divide-y">
            {moved.map(({ slug, name, date }) => (
              <li key={slug} className="flex justify-between gap-4 py-1.5">
                <span>{name}</span>
                <span className="shrink-0 text-muted-foreground tabular-nums">
                  {formatDayHeading(date, today)}
                </span>
              </li>
            ))}
          </ul>
        </div>
      )}
      {dropped.length > 0 && (
        <div className="space-y-1.5">
          <h3 className="font-medium">Não cabe mais nesta semana</h3>
          <p className="text-muted-foreground">{dropped.join(', ')}</p>
        </div>
      )}
    </div>
  )
}
