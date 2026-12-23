import { Button } from '@repo/ui/components/button'
import { useMutation } from '@tanstack/react-query'

interface TerminalCommandProps {
  instruction: string
  command: string
}

export function TerminalCommand({ instruction, command }: TerminalCommandProps) {
  const copy = useMutation({ mutationFn: () => navigator.clipboard.writeText(command) })
  const label = copy.isSuccess ? 'Copiado' : 'Copiar'

  return (
    <div className="space-y-2 text-sm">
      <p>{instruction}</p>
      <div className="flex items-start gap-2">
        <code className="min-w-0 flex-1 select-all break-words rounded-md bg-muted px-3 py-1.5">
          {command}
        </code>
        <Button
          variant="outline"
          size="sm"
          aria-label={`${label}: ${command}`}
          onClick={() => copy.mutate()}
        >
          {label}
        </Button>
      </div>
      {copy.isError && (
        <p role="alert" className="text-destructive">
          Não deu para copiar. Selecione o comando e copie.
        </p>
      )}
    </div>
  )
}
