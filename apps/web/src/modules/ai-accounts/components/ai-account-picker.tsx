import type { AiAccountsResponse } from '@repo/api-types'
import { useId } from 'react'
import { useSelectAiAccount } from '../hooks/use-select-ai-account'
import { AiAccountOption } from './ai-account-option'

interface AiAccountPickerProps {
  accounts: AiAccountsResponse
}

export function AiAccountPicker({ accounts }: AiAccountPickerProps) {
  const groupName = useId()
  const selectAccount = useSelectAiAccount()
  const selected = selectAccount.isPending
    ? selectAccount.variables.body.provider
    : accounts.selected

  return (
    <div className="space-y-2">
      <fieldset>
        <legend className="font-semibold">Quem responde às suas dúvidas</legend>
        <div className="divide-y">
          {accounts.accounts.map((account) => (
            <AiAccountOption
              key={account.provider}
              account={account}
              groupName={groupName}
              isSelected={account.provider === selected}
              onSelect={() => selectAccount.mutate({ body: { provider: account.provider } })}
            />
          ))}
        </div>
      </fieldset>
      <output className="block text-sm text-muted-foreground">
        {selectAccount.isPending && 'Salvando…'}
      </output>
      {selectAccount.isError && (
        <p role="alert" className="text-sm text-destructive">
          Não deu para salvar a escolha. Tente de novo em instantes.
        </p>
      )}
    </div>
  )
}
