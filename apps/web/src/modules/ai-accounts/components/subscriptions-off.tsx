import { enableCommand } from '../utils/describe'
import { TerminalCommand } from './terminal-command'

export function SubscriptionsOff() {
  return (
    <div className="space-y-4">
      <div className="space-y-1">
        <h2 className="font-semibold">O uso das suas assinaturas está desligado</h2>
        <p className="text-sm text-muted-foreground">
          Só dá para ligar no seu próprio computador. Depois do comando, reinicie a API.
        </p>
      </div>
      <TerminalCommand instruction="Para ligar, rode no seu terminal:" command={enableCommand} />
    </div>
  )
}
