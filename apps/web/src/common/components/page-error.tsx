import { Button } from '@repo/ui/components/button'
import { useQueryClient } from '@tanstack/react-query'
import { useRouter } from '@tanstack/react-router'

export function PageError() {
  const router = useRouter()
  const queryClient = useQueryClient()

  async function retry() {
    await router.invalidate()
    await queryClient.invalidateQueries()
  }

  return (
    <div role="alert" className="flex flex-col items-center gap-4 px-4 py-24 text-center">
      <h1 className="text-xl font-semibold">Algo não funcionou por aqui</h1>
      <p className="text-muted-foreground">
        O problema é nosso, não seu. Tente de novo em instantes.
      </p>
      <Button onClick={retry}>Tentar de novo</Button>
    </div>
  )
}
