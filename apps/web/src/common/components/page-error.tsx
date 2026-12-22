import { Button } from '@repo/ui/components/button'
import { useRouter } from '@tanstack/react-router'

export function PageError() {
  const router = useRouter()

  return (
    <div role="alert" className="flex flex-col items-center gap-4 px-4 py-24 text-center">
      <h1 className="text-xl font-semibold">Algo não funcionou por aqui</h1>
      <p className="text-muted-foreground">
        O problema é nosso, não seu. Tente de novo em instantes.
      </p>
      <Button onClick={() => router.invalidate()}>Tentar de novo</Button>
    </div>
  )
}
