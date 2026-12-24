import { Radio } from '@repo/ui/components/radio'
import { useId } from 'react'

interface PositionOptionProps {
  name: string
  value: string
  label: string
  detail?: string
  isChecked: boolean
  onChange: (value: string) => void
}

export function PositionOption({
  name,
  value,
  label,
  detail,
  isChecked,
  onChange,
}: PositionOptionProps) {
  const id = useId()

  return (
    <label
      htmlFor={id}
      className="flex min-h-13 cursor-pointer items-center gap-3 px-5 py-3 transition-colors hover:bg-muted has-checked:bg-primary-soft has-disabled:cursor-not-allowed"
    >
      <Radio
        id={id}
        name={name}
        value={value}
        checked={isChecked}
        onChange={() => onChange(value)}
      />
      <span className="min-w-0 flex-1 text-sm font-medium break-words">{label}</span>
      {detail && (
        <span className="shrink-0 text-xs text-muted-foreground tabular-nums">{detail}</span>
      )}
    </label>
  )
}
