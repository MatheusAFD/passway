import type { AiAccountResponse, AiAccountStatus, AiProvider } from '@repo/api-types'

interface NextStep {
  instruction: string
  command: string
}

interface ProviderCommands {
  install: string
  signIn: string
}

export const enableCommand = 'dotnet user-secrets --id passway-api set Tutor:Provider Subscription'

export const providerNames: Record<AiProvider, string> = {
  Claude: 'Claude',
  ChatGpt: 'ChatGPT',
}

export const statusLabels: Record<AiAccountStatus, string> = {
  Connected: 'Conectado',
  SignedOut: 'Falta entrar',
  NotInstalled: 'Falta instalar',
  NotSubscription: 'Entrou sem assinatura',
}

const commands: Record<AiProvider, ProviderCommands> = {
  Claude: {
    install: 'brew install --cask claude-code',
    signIn: 'claude auth login --claudeai',
  },
  ChatGpt: {
    install: 'brew install --cask codex',
    signIn: 'codex login',
  },
}

export function describeNextStep({ provider, status }: AiAccountResponse): NextStep | null {
  const { install, signIn } = commands[provider]

  switch (status) {
    case 'Connected':
      return null
    case 'NotInstalled':
      return { instruction: 'Para instalar, rode no seu terminal:', command: install }
    case 'SignedOut':
      return { instruction: 'Para entrar, rode no seu terminal:', command: signIn }
    case 'NotSubscription':
      return {
        instruction: 'Para entrar com a conta que tem a assinatura, rode no seu terminal:',
        command: signIn,
      }
  }
}
