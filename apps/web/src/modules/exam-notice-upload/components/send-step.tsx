import { ArchesLoader } from '@/common/components/arches-loader'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { Button } from '@repo/ui/components/button'
import { FileUp } from '@repo/ui/components/icons'
import { cn } from '@repo/ui/lib/utils'
import { type DragEvent, useId, useState } from 'react'
import { useUploadExamNotice } from '../hooks/use-upload-exam-notice'
import { explainError } from '../utils/errors'
import { MAX_PDF_MEGABYTES, checkPdfFile } from '../utils/pdf-file'
import { UploadError } from './upload-error'

interface SendStepProps {
  onSent: () => void
  onBack?: () => void
}

export function SendStep({ onSent, onBack }: SendStepProps) {
  const inputId = useId()
  const notesId = useId()
  const [isDragging, setIsDragging] = useState(false)
  const [refusal, setRefusal] = useState<string | null>(null)
  const { uploadExamNotice, isPending, error, reset } = useUploadExamNotice()
  const message =
    refusal ??
    (error &&
      explainError(
        error,
        [HttpStatusCodes.PAYLOAD_TOO_LARGE, HttpStatusCodes.UNPROCESSABLE_ENTITY],
        'Não deu para enviar o PDF agora. Tente de novo em instantes.',
      ))

  function send(file: File | undefined) {
    if (!file || isPending) return
    const problem = checkPdfFile(file)
    setRefusal(problem)
    reset()
    if (!problem) uploadExamNotice(file, onSent)
  }

  function drop(event: DragEvent) {
    event.preventDefault()
    setIsDragging(false)
    send(event.dataTransfer.files[0])
  }

  return (
    <div className="space-y-4">
      {message && <UploadError message={message} />}

      <input
        id={inputId}
        type="file"
        accept="application/pdf"
        aria-describedby={notesId}
        disabled={isPending}
        onChange={(event) => {
          send(event.target.files?.[0])
          event.target.value = ''
        }}
        className="peer sr-only"
      />
      {isPending ? (
        <output className="grid min-h-64 place-content-center justify-items-center gap-2 rounded-2xl border bg-card text-sm text-muted-foreground shadow-card">
          <span>Lendo o PDF…</span>
          <ArchesLoader />
        </output>
      ) : (
        <label
          htmlFor={inputId}
          onDragOver={(event) => {
            event.preventDefault()
            setIsDragging(true)
          }}
          onDragLeave={() => setIsDragging(false)}
          onDrop={drop}
          className={cn(
            'flex min-h-64 cursor-pointer flex-col items-center justify-center gap-3 rounded-2xl border-2 border-dashed border-input bg-card px-6 py-10 text-center shadow-card transition-colors hover:border-primary hover:bg-primary-soft/40 peer-focus-visible:outline-2 peer-focus-visible:outline-offset-2 peer-focus-visible:outline-primary',
            isDragging && 'border-primary bg-primary-soft',
          )}
        >
          <span className="grid size-12 place-items-center rounded-full bg-primary-soft text-primary-soft-foreground">
            <FileUp aria-hidden="true" className="size-6" />
          </span>
          <span className="font-medium">Escolher o PDF do edital</span>
          <span className="text-sm text-muted-foreground">
            {`Ou arraste o arquivo para cá. Até ${MAX_PDF_MEGABYTES} MB.`}
          </span>
        </label>
      )}

      <ul id={notesId} className="space-y-1 px-1 text-sm text-muted-foreground">
        <li>Baixe o edital no site da banca. O arquivo PDF não fica guardado aqui.</li>
        <li>PDF só com imagens, como uma foto ou digitalização, não funciona.</li>
      </ul>

      {onBack && !isPending && (
        <Button variant="ghost" onClick={onBack}>
          Continuar com o PDF anterior
        </Button>
      )}
    </div>
  )
}
