import { Check } from '@repo/ui/components/icons'
import { cn } from '@repo/ui/lib/utils'

export const uploadSteps = [
  { step: 'send', name: 'Enviar', title: 'Envie o PDF do edital' },
  { step: 'position', name: 'Cargo', title: 'Qual é o seu cargo?' },
  { step: 'check', name: 'Conferir', title: 'Confira antes de adicionar' },
] as const

export type UploadStep = (typeof uploadSteps)[number]['step']

interface UploadStepsProps {
  current: UploadStep
}

export function UploadSteps({ current }: UploadStepsProps) {
  const currentIndex = uploadSteps.findIndex(({ step }) => step === current)

  return (
    <ol aria-label="Etapas" className="flex items-center gap-2 text-sm">
      {uploadSteps.map(({ step, name }, index) => (
        <li
          key={step}
          aria-current={step === current ? 'step' : undefined}
          className="flex flex-1 items-center gap-2 last:flex-none"
        >
          <span
            className={cn(
              'grid size-6 shrink-0 place-items-center rounded-full border text-xs font-medium tabular-nums',
              index < currentIndex && 'border-primary bg-primary-soft text-primary-soft-foreground',
              index === currentIndex && 'border-primary bg-primary text-primary-foreground',
              index > currentIndex && 'text-muted-foreground',
            )}
          >
            {index < currentIndex ? <Check aria-hidden="true" className="size-3.5" /> : index + 1}
          </span>
          <span className={cn(step === current ? 'font-medium' : 'text-muted-foreground')}>
            {name}
            {index < currentIndex && <span className="sr-only">, feito</span>}
          </span>
          {index < uploadSteps.length - 1 && (
            <span aria-hidden="true" className="h-px flex-1 bg-border" />
          )}
        </li>
      ))}
    </ol>
  )
}
