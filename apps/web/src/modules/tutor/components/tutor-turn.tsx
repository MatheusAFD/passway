interface TutorTurnProps {
  message: string
  reply: string
}

export function TutorTurn({ message, reply }: TutorTurnProps) {
  return (
    <div className="space-y-2 break-words">
      <p className="text-sm">
        <span className="font-medium">Você:</span> {message}
      </p>
      <div className="rounded-md bg-muted p-4">
        <p className="text-sm font-medium">IA</p>
        <p className="whitespace-pre-line">{reply || 'Pensando…'}</p>
      </div>
    </div>
  )
}
