import type { StudyPriority } from '@repo/api-types'
import { Label } from '@repo/ui/components/label'
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@repo/ui/components/select'
import { useId } from 'react'

interface PriorityFieldProps {
  value: StudyPriority
  isDisabled: boolean
  onChange: (priority: StudyPriority) => void
}

export function PriorityField({ value, isDisabled, onChange }: PriorityFieldProps) {
  const id = useId()

  return (
    <div className="flex flex-wrap items-center justify-between gap-x-6 gap-y-2 border-t pt-4">
      <div className="space-y-0.5">
        <Label htmlFor={id}>Prioridade no plano</Label>
        <p id={`${id}-hint`} className="text-sm text-muted-foreground">
          Com prioridade alta, este edital ganha mais tempo na sua semana.
        </p>
      </div>
      <Select value={value} disabled={isDisabled} onValueChange={onChange}>
        <SelectTrigger id={id} aria-describedby={`${id}-hint`} className="w-36">
          <SelectValue />
        </SelectTrigger>
        <SelectContent>
          <SelectItem value="Normal">Normal</SelectItem>
          <SelectItem value="High">Alta</SelectItem>
        </SelectContent>
      </Select>
    </div>
  )
}
