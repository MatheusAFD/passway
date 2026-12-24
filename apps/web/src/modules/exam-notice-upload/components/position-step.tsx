import { ArchesLoader } from '@/common/components/arches-loader'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import type { ExamNoticeDraftResponse } from '@repo/api-types'
import { Button, buttonVariants } from '@repo/ui/components/button'
import { Card } from '@repo/ui/components/card'
import { Link } from '@tanstack/react-router'
import { type FormEvent, useState } from 'react'
import { useAnalyzeExamNotice } from '../hooks/use-analyze-exam-notice'
import { explainError, isAboutAiAccount } from '../utils/errors'
import { OTHER_POSITION, type PositionErrors, checkPosition } from '../utils/position'
import { PositionOption } from './position-option'
import { TextField } from './text-field'
import { UploadError } from './upload-error'

interface PositionStepProps {
  draft: ExamNoticeDraftResponse
  onAnalyzed: () => void
  onSendAnother: () => void
  onBackToCheck?: () => void
}

const explainedStatuses = [
  HttpStatusCodes.BAD_REQUEST,
  HttpStatusCodes.NOT_FOUND,
  HttpStatusCodes.CONFLICT,
  HttpStatusCodes.TOO_MANY_REQUESTS,
  HttpStatusCodes.BAD_GATEWAY,
]

export function PositionStep({
  draft: { positions, pageCount, review },
  onAnalyzed,
  onSendAnother,
  onBackToCheck,
}: PositionStepProps) {
  const hasList = positions.length > 0
  const analyzed = positions.find(({ name }) => name === review?.positionName)
  const [form, setForm] = useState({
    choice: hasList ? String(analyzed?.number ?? '') : OTHER_POSITION,
    name: '',
    firstPage: '',
    lastPage: '',
  })
  const [errors, setErrors] = useState<PositionErrors>({})
  const { analyzeExamNotice, isPending, error } = useAnalyzeExamNotice()
  const isManual = form.choice === OTHER_POSITION

  function change(field: keyof typeof form, value: string) {
    setForm({ ...form, [field]: value })
    setErrors({})
  }

  function compare(event: FormEvent) {
    event.preventDefault()
    const checked = checkPosition(form, pageCount)
    if ('errors' in checked) {
      setErrors(checked.errors)
      return
    }
    analyzeExamNotice(checked.request, onAnalyzed)
  }

  return (
    <form noValidate onSubmit={compare} className="space-y-4">
      <Card className="overflow-hidden">
        <fieldset disabled={isPending} className="min-w-0 divide-y">
          <legend className="sr-only">Seu cargo</legend>
          {hasList ? (
            <>
              {positions.map(({ number, name }) => (
                <PositionOption
                  key={number}
                  name="position"
                  value={String(number)}
                  label={name}
                  detail={`Cargo ${number}`}
                  isChecked={form.choice === String(number)}
                  onChange={(value) => change('choice', value)}
                />
              ))}
              <PositionOption
                name="position"
                value={OTHER_POSITION}
                label="Meu cargo não está na lista"
                isChecked={isManual}
                onChange={(value) => change('choice', value)}
              />
            </>
          ) : (
            <p className="px-5 py-4 text-sm">
              Não achei a lista de cargos neste PDF. Diga o nome do seu e em que páginas está o
              conteúdo dele.
            </p>
          )}
          {isManual && (
            <div className="grid grid-cols-2 gap-4 bg-muted/50 p-5">
              <TextField
                label="Nome do cargo"
                className="col-span-2"
                maxLength={160}
                value={form.name}
                problem={errors.name}
                onChange={(event) => change('name', event.target.value)}
              />
              <TextField
                label="Primeira página"
                inputMode="numeric"
                value={form.firstPage}
                problem={errors.firstPage}
                onChange={(event) => change('firstPage', event.target.value)}
              />
              <TextField
                label="Última página"
                inputMode="numeric"
                value={form.lastPage}
                problem={errors.lastPage}
                onChange={(event) => change('lastPage', event.target.value)}
              />
              <p className="col-span-2 text-xs text-muted-foreground">
                {`São as páginas do conteúdo programático. O PDF tem ${pageCount}.`}
              </p>
            </div>
          )}
        </fieldset>
      </Card>

      {errors.choice && <UploadError message={errors.choice} />}
      {error && (
        <UploadError
          message={explainError(
            error,
            explainedStatuses,
            'Não deu para comparar agora. Tente de novo em instantes.',
          )}
        >
          {isAboutAiAccount(error) && (
            <Link to="/ai-accounts" className={buttonVariants({ variant: 'outline', size: 'sm' })}>
              Conectar IA
            </Link>
          )}
        </UploadError>
      )}

      <output className="block">
        {isPending && (
          <span className="grid justify-items-center gap-2 pt-4 text-center">
            <span className="text-sm text-balance text-muted-foreground">
              Comparando o edital com o que você já estuda. Leva cerca de um minuto.
            </span>
            <ArchesLoader />
          </span>
        )}
      </output>

      {!isPending && (
        <div className="space-y-3">
          <p className="text-sm text-muted-foreground">
            A comparação usa a sua própria IA e leva cerca de um minuto.
          </p>
          <div className="flex flex-col gap-2 sm:flex-row sm:flex-wrap sm:items-center">
            <Button type="submit">Comparar com o que eu já estudo</Button>
            {onBackToCheck && (
              <Button type="button" variant="outline" onClick={onBackToCheck}>
                Voltar para a conferência
              </Button>
            )}
            <Button type="button" variant="ghost" className="sm:ml-auto" onClick={onSendAnother}>
              Enviar outro PDF
            </Button>
          </div>
        </div>
      )}
    </form>
  )
}
