import { Button } from '@repo/ui/components/button'
import { Check } from '@repo/ui/components/icons'
import { cn } from '@repo/ui/lib/utils'
import { useSetSessionCompleted } from '../hooks/use-set-session-completed'

interface SessionToggleProps {
  id: string
  title: string
  isCompleted: boolean
}

export function SessionToggle({ id, title, isCompleted }: SessionToggleProps) {
  const setCompleted = useSetSessionCompleted()

  return (
    <Button
      variant="bare"
      size="bare"
      aria-label={`${isCompleted ? 'Desfazer' : 'Concluí'}: ${title}`}
      title={isCompleted ? 'Desfazer' : 'Marcar como concluída'}
      disabled={setCompleted.isPending}
      onClick={() => setCompleted.mutate({ id, isCompleted: !isCompleted })}
      className="group relative -m-2.5 size-11 shrink-0 justify-center disabled:opacity-60"
    >
      <span
        className={cn(
          'flex h-7 w-6 items-center justify-center rounded-t-full rounded-b-sm border-2 bg-card transition-colors duration-300',
          isCompleted
            ? 'border-primary bg-primary text-primary-foreground'
            : 'border-muted-foreground/60 text-transparent group-hover:border-primary group-hover:text-primary',
          setCompleted.isError && 'border-destructive',
        )}
      >
        <Check
          aria-hidden="true"
          strokeWidth={3}
          className={cn('size-3.5', isCompleted && 'animate-stamp')}
        />
      </span>
      {setCompleted.isError && (
        <span role="alert" className="sr-only">
          Não deu para salvar. Tente de novo em instantes.
        </span>
      )}
    </Button>
  )
}
