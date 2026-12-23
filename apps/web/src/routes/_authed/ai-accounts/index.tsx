import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { AiAccountPicker } from '@/modules/ai-accounts/components/ai-account-picker'
import { SubscriptionsOff } from '@/modules/ai-accounts/components/subscriptions-off'
import { getAiAccountsOptions } from '@repo/api-types/react-query'
import { Button } from '@repo/ui/components/button'
import { Card, CardContent } from '@repo/ui/components/card'
import { useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/ai-accounts/')({ component: AiAccountsPage })

function AiAccountsPage() {
  const {
    data: accounts,
    isPending,
    isError,
    isFetching,
    refetch,
  } = useQuery(getAiAccountsOptions())

  if (isPending) return <PageLoading />
  if (!accounts) return <PageError />

  return (
    <div className="space-y-6">
      <header className="space-y-1">
        <h1 className="text-2xl font-semibold">Conectar IA</h1>
        <p className="text-sm text-muted-foreground">
          Use a assinatura que você já paga. Nenhuma chave de API é usada.
        </p>
      </header>

      <Card>
        <CardContent className="space-y-4 pt-6">
          {accounts.isEnabled ? <AiAccountPicker accounts={accounts} /> : <SubscriptionsOff />}
          {isError && (
            <p role="alert" className="text-sm text-destructive">
              Não deu para verificar agora. Tente de novo em instantes.
            </p>
          )}
          <Button
            variant="outline"
            aria-busy={isFetching}
            onClick={() => refetch({ cancelRefetch: false })}
          >
            {isFetching ? 'Verificando…' : 'Verificar de novo'}
          </Button>
        </CardContent>
      </Card>
    </div>
  )
}
