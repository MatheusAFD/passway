import type { SkippedSubjectResponse } from '@repo/api-types'
import { Card } from '@repo/ui/components/card'
import { DisclosureButton, DisclosureContent } from '@repo/ui/components/disclosure'
import { useId, useState } from 'react'

const listFormatter = new Intl.ListFormat('pt-BR')

interface SkippedSubjectsProps {
  subjects: SkippedSubjectResponse[]
}

export function SkippedSubjects({ subjects }: SkippedSubjectsProps) {
  const contentId = useId()
  const [isOpen, setIsOpen] = useState(false)

  if (subjects.length === 0) return null

  return (
    <Card className="overflow-hidden">
      <h3>
        <DisclosureButton
          isOpen={isOpen}
          aria-controls={contentId}
          onClick={() => setIsOpen(!isOpen)}
          className="min-h-16 w-full gap-3 rounded-none px-5 py-3 -outline-offset-2"
        >
          <span className="flex min-w-0 flex-col">
            <span className="font-medium">{`Não entraram (${subjects.length})`}</span>
            <span className="text-sm text-muted-foreground">
              {`O edital diz que são de outros cargos ou só da prova discursiva: ${listFormatter.format(subjects.map(({ name }) => name))}.`}
            </span>
          </span>
        </DisclosureButton>
      </h3>
      <DisclosureContent id={contentId} isOpen={isOpen}>
        <ul className="divide-y border-t">
          {subjects.map(({ name, text }) => (
            <li key={text} className="space-y-1 px-5 py-4 text-sm">
              <p className="font-medium">{name}</p>
              <p className="break-words text-muted-foreground">{text}</p>
            </li>
          ))}
        </ul>
        <p className="border-t px-5 py-4 text-sm text-muted-foreground">
          Algo aqui é do seu cargo? Em “Trocar de cargo”, escolha “Meu cargo não está na lista” e
          diga as páginas do conteúdo.
        </p>
      </DisclosureContent>
    </Card>
  )
}
