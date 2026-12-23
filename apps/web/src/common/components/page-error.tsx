import { PageMessage } from '@/common/components/page-message'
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
    <PageMessage
      role="alert"
      title="Algo não funcionou por aqui"
      description="O problema é nosso, não seu. Tente de novo em instantes."
    >
      <Button onClick={retry}>Tentar de novo</Button>
    </PageMessage>
  )
}
