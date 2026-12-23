import { cn } from '@/lib/utils'

interface ArchesProps {
  isLit?: boolean
  className?: string
}

const CENTER = 200
const FLOOR = 400
const LEG = 150
const radii = [34, 64, 94, 124, 154, 184]

export function Arches({ isLit = false, className }: ArchesProps) {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 400 400"
      fill="none"
      stroke="currentColor"
      className={cn('pointer-events-none', className)}
    >
      {radii.map((radius, index) => (
        <path
          key={radius}
          d={`M${CENTER - radius} ${FLOOR}V${FLOOR - LEG}a${radius} ${radius} 0 0 1 ${radius * 2} 0V${FLOOR}`}
          strokeOpacity={1 - index / radii.length}
          strokeWidth={1.5}
          className={cn(
            index === 0 && (isLit ? 'animate-fade-in fill-light stroke-light' : 'fill-current'),
          )}
          fillOpacity={isLit ? 1 : 0.3}
          vectorEffect="non-scaling-stroke"
        />
      ))}
    </svg>
  )
}
