import { DisclosureButton, DisclosureContent } from '@repo/ui/components/disclosure'
import { useId, useState } from 'react'

interface QuestionBodyProps {
  passage: string | null | undefined
  command: string | null
  statement: string
}

export function QuestionBody({ passage, command, statement }: QuestionBodyProps) {
  const passageId = useId()
  const [isPassageOpen, setIsPassageOpen] = useState(true)

  return (
    <>
      {passage && (
        <div className="rounded-lg bg-muted text-base">
          <DisclosureButton
            isOpen={isPassageOpen}
            aria-controls={passageId}
            onClick={() => setIsPassageOpen(!isPassageOpen)}
            className="min-h-11 w-full px-4 text-sm font-medium"
          >
            Texto de apoio
          </DisclosureButton>
          <DisclosureContent id={passageId} isOpen={isPassageOpen}>
            <p className="px-4 pt-1 pb-4 whitespace-pre-line">{passage}</p>
          </DisclosureContent>
        </div>
      )}
      {command && <p className="text-muted-foreground">{command}</p>}
      <p className="whitespace-pre-line text-[1.0625rem]">{statement}</p>
    </>
  )
}
