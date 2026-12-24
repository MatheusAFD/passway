import { ConfirmDialog } from '@/common/components/confirm-dialog'
import { getExamNoticeQueryKey } from '@repo/api-types/react-query'
import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { useRemoveExamNotice } from '../hooks/use-remove-exam-notice'

interface RemoveExamNoticeProps {
  slug: string
}

export function RemoveExamNotice({ slug }: RemoveExamNoticeProps) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const removeExamNotice = useRemoveExamNotice()

  async function leave() {
    await navigate({ to: '/exam-notices' })
    queryClient.removeQueries({ queryKey: getExamNoticeQueryKey({ path: { slug } }) })
  }

  return (
    <div className="flex justify-end">
      <ConfirmDialog
        trigger="Remover edital"
        triggerVariant="ghost"
        title="Remover este edital?"
        description="Ele sai da sua lista e do seu plano. Suas respostas e simulados continuam guardados."
        cancelLabel="Manter edital"
        confirmLabel="Remover"
        isPending={removeExamNotice.isPending}
        error={removeExamNotice.isError && 'Não deu para remover agora. Tente de novo.'}
        onConfirm={() => removeExamNotice.mutate({ path: { slug } }, { onSuccess: leave })}
      />
    </div>
  )
}
