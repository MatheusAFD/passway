import type { AiAccountResponse } from '@repo/api-types'
import { Label } from '@repo/ui/components/label'
import { Radio } from '@repo/ui/components/radio'
import { useId } from 'react'
import { describeNextStep, providerNames, statusLabels } from '../utils/describe'
import { TerminalCommand } from './terminal-command'

interface AiAccountOptionProps {
  account: AiAccountResponse
  groupName: string
  isSelected: boolean
  onSelect: () => void
}

export function AiAccountOption({
  account,
  groupName,
  isSelected,
  onSelect,
}: AiAccountOptionProps) {
  const id = useId()
  const nextStep = describeNextStep(account)

  return (
    <div className="space-y-3 py-4">
      <div className="flex items-center gap-3">
        <Radio id={id} name={groupName} checked={isSelected} onChange={onSelect} />
        <Label htmlFor={id} className="flex flex-1 flex-wrap justify-between gap-x-4 gap-y-1 py-1">
          <span>{providerNames[account.provider]}</span>{' '}
          <span className="font-normal text-muted-foreground">{statusLabels[account.status]}</span>
        </Label>
      </div>
      {nextStep && (
        <div className="space-y-2 pl-7">
          {isSelected && (
            <p className="text-sm font-medium">As respostas só funcionam depois de conectar.</p>
          )}
          <TerminalCommand key={nextStep.command} {...nextStep} />
        </div>
      )}
    </div>
  )
}
