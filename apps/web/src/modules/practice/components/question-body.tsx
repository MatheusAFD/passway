interface QuestionBodyProps {
  passage: string | null | undefined
  command: string | null
  statement: string
}

export function QuestionBody({ passage, command, statement }: QuestionBodyProps) {
  return (
    <>
      {passage && (
        <details open className="rounded-lg bg-muted px-4 py-3 text-base">
          <summary className="text-sm font-medium">Texto de apoio</summary>
          <p className="mt-3 whitespace-pre-line">{passage}</p>
        </details>
      )}
      {command && <p className="text-muted-foreground">{command}</p>}
      <p className="whitespace-pre-line text-[1.0625rem]">{statement}</p>
    </>
  )
}
