interface QuestionBodyProps {
  passage: string | null | undefined
  command: string | null
  statement: string
}

export function QuestionBody({ passage, command, statement }: QuestionBodyProps) {
  return (
    <>
      {passage && (
        <details open className="rounded-md bg-muted p-4 text-sm">
          <summary className="cursor-pointer font-medium">Texto de apoio</summary>
          <p className="mt-3 whitespace-pre-line">{passage}</p>
        </details>
      )}
      {command && <p className="text-muted-foreground">{command}</p>}
      <p className="whitespace-pre-line text-lg">{statement}</p>
    </>
  )
}
