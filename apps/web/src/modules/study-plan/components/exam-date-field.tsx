import { Input } from '@repo/ui/components/input'
import { Label } from '@repo/ui/components/label'
import { type ComponentProps, useId } from 'react'
import { FieldError } from './field-error'

interface ExamDateFieldProps {
  examNoticeName?: string
  hasExamPassed: boolean
  isUndated: boolean
  today: string
  input: ComponentProps<'input'>
  error?: string
}

export function ExamDateField({
  examNoticeName,
  hasExamPassed,
  isUndated,
  today,
  input,
  error,
}: ExamDateFieldProps) {
  const id = useId()

  return (
    <div className="flex flex-wrap items-center justify-between gap-x-6 gap-y-2 py-4">
      <div className="space-y-1">
        <Label htmlFor={id} className="font-semibold">
          Data da prova{' '}
          {examNoticeName && (
            <span className="block font-normal text-muted-foreground">{examNoticeName}</span>
          )}
        </Label>
        {hasExamPassed && (
          <p className="text-sm text-muted-foreground">
            A prova deste edital já passou. Escolha uma data para mirar.
          </p>
        )}
        {!hasExamPassed && isUndated && (
          <p className="text-sm text-muted-foreground">
            Ainda sem data? Deixe em branco e coloque quando sair.
          </p>
        )}
        <FieldError id={`${id}-error`} message={error} />
      </div>
      <Input
        id={id}
        type="date"
        min={today}
        className="w-44"
        aria-invalid={!!error}
        aria-describedby={error && `${id}-error`}
        {...input}
      />
    </div>
  )
}
