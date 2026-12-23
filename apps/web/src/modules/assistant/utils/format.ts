const hourFormatter = new Intl.DateTimeFormat('pt-BR', {
  hour: 'numeric',
  hourCycle: 'h23',
  timeZone: 'America/Sao_Paulo',
})

export function formatMessageCount(count: number): string {
  return `${count} ${count === 1 ? 'mensagem' : 'mensagens'}`
}

export function formatGreeting(now: Date): string {
  const hour = Number(hourFormatter.format(now))
  if (hour < 5 || hour >= 18) return 'Boa noite'
  return hour < 12 ? 'Bom dia' : 'Boa tarde'
}
