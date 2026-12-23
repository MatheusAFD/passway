import { Button } from '@repo/ui/components/button'
import { cn } from '@repo/ui/lib/utils'
import type { ReactNode } from 'react'

interface SearchOptionProps {
  id: string
  title: string
  detail?: string
  icon: ReactNode
  isActive: boolean
  isDisabled: boolean
  onHover: () => void
  onChoose: () => void
}

export function SearchOption({
  id,
  title,
  detail,
  icon,
  isActive,
  isDisabled,
  onHover,
  onChoose,
}: SearchOptionProps) {
  return (
    <Button
      variant="bare"
      size="bare"
      id={id}
      // biome-ignore lint/a11y/useSemanticElements: an option element only works inside a select
      role="option"
      aria-selected={isActive}
      tabIndex={-1}
      disabled={isDisabled}
      onPointerMove={onHover}
      onClick={onChoose}
      className={cn('min-h-12 w-full gap-3 rounded-xl px-3 py-2 text-sm', isActive && 'bg-accent')}
    >
      <span
        className={cn(
          'flex size-8 shrink-0 items-center justify-center rounded-t-full rounded-b-md bg-muted text-muted-foreground transition-colors',
          isActive && 'bg-card text-primary',
        )}
      >
        {icon}
      </span>{' '}
      <span className="min-w-0 flex-1">
        <span className="block truncate font-medium">{title}</span>{' '}
        {detail && (
          <span className="block truncate text-xs text-muted-foreground tabular-nums">
            {detail}
          </span>
        )}
      </span>
    </Button>
  )
}
