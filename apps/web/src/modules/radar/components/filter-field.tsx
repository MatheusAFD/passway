import { Label } from '@repo/ui/components/label'
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@repo/ui/components/select'
import { useId } from 'react'

interface FilterFieldProps<T extends string> {
  label: string
  names: Record<T, string>
  value: T
  onChange: (value: T) => void
}

export function FilterField<T extends string>({
  label,
  names,
  value,
  onChange,
}: FilterFieldProps<T>) {
  const id = useId()

  return (
    <div className="min-w-0 space-y-1.5">
      <Label htmlFor={id}>{label}</Label>
      <Select value={value} onValueChange={onChange}>
        <SelectTrigger id={id}>
          <SelectValue />
        </SelectTrigger>
        <SelectContent>
          {Object.entries<string>(names).map(([option, name]) => (
            <SelectItem key={option} value={option} className="pointer-coarse:min-h-11">
              {name}
            </SelectItem>
          ))}
        </SelectContent>
      </Select>
    </div>
  )
}
