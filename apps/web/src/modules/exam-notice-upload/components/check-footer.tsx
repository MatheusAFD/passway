import { ConfirmDialog } from '@/common/components/confirm-dialog'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import type { AddedExamNoticeResponse, ConfirmExamNoticeRequest } from '@repo/api-types'
import { getExamNoticeDraftQueryKey } from '@repo/api-types/react-query'
import { Button } from '@repo/ui/components/button'
import { Card } from '@repo/ui/components/card'
import { useQueryClient } from '@tanstack/react-query'
import { useId } from 'react'
import { useConfirmExamNotice } from '../hooks/use-confirm-exam-notice'
import { useDiscardDraft } from '../hooks/use-discard-draft'
import { explainError } from '../utils/errors'
import { UploadError } from './upload-error'

interface CheckFooterProps {
  missing: string | null
  buildRequest: () => ConfirmExamNoticeRequest | null
  onAdded: (notice: AddedExamNoticeResponse) => void
  onChangePosition: () => void
}

export function CheckFooter({
  missing,
  buildRequest,
  onAdded,
  onChangePosition,
}: CheckFooterProps) {
  const missingId = useId()
  const queryClient = useQueryClient()
  const confirm = useConfirmExamNotice()
  const discard = useDiscardDraft()

  function add() {
    const body = buildRequest()
    if (body) confirm.mutate({ body }, { onSuccess: onAdded })
  }

  return (
    <div className="space-y-3 lg:sticky lg:bottom-4 lg:z-10">
      {confirm.error && (
        <UploadError
          message={explainError(
            confirm.error,
            [HttpStatusCodes.BAD_REQUEST, HttpStatusCodes.NOT_FOUND, HttpStatusCodes.CONFLICT],
            'Não deu para adicionar agora. Tente de novo em instantes.',
          )}
        >
          {(confirm.error.status === HttpStatusCodes.CONFLICT ||
            confirm.error.status === HttpStatusCodes.NOT_FOUND) && (
            <Button
              variant="outline"
              size="sm"
              onClick={() => {
                confirm.reset()
                queryClient.resetQueries({ queryKey: getExamNoticeDraftQueryKey() })
              }}
            >
              Atualizar
            </Button>
          )}
        </UploadError>
      )}
      <Card className="space-y-3 p-4">
        <output className="block text-sm text-muted-foreground">
          <span id={missingId}>{missing ?? 'Tudo certo. Pode adicionar.'}</span>
        </output>
        <div className="flex flex-col gap-2 sm:flex-row sm:items-center">
          <Button
            disabled={!!missing || confirm.isPending}
            aria-describedby={missingId}
            onClick={add}
          >
            {confirm.isPending ? 'Adicionando…' : 'Adicionar edital'}
          </Button>
          <Button variant="outline" disabled={confirm.isPending} onClick={onChangePosition}>
            Trocar de cargo
          </Button>
          <div className="flex flex-col sm:ml-auto">
            <ConfirmDialog
              trigger="Descartar"
              triggerVariant="ghost"
              title="Descartar este edital?"
              description="O que você conferiu aqui se perde. Para adicionar depois, é só enviar o PDF de novo."
              cancelLabel="Continuar conferindo"
              confirmLabel="Descartar edital"
              isPending={discard.isPending}
              error={discard.isError && 'Não deu para descartar agora. Tente de novo.'}
              onConfirm={() => discard.mutate({})}
            />
          </div>
        </div>
      </Card>
    </div>
  )
}
