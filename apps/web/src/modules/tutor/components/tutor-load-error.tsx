import { Button } from '@repo/ui/components/button'

interface TutorLoadErrorProps {
  message: string
  onRetry: () => void
}

export function TutorLoadError({ message, onRetry }: TutorLoadErrorProps) {
  return (
    <div role="alert" className="space-y-2 text-sm">
      <p className="text-destructive">{message}</p>
      <Button variant="outline" size="sm" onClick={onRetry}>
        Tentar de novo
      </Button>
    </div>
  )
}
