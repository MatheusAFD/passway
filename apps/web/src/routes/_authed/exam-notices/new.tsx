import { BackLink } from '@/common/components/back-link'
import { PageError } from '@/common/components/page-error'
import { PageHeader } from '@/common/components/page-header'
import { PageLoading } from '@/common/components/page-loading'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { AddedNotice } from '@/modules/exam-notice-upload/components/added-notice'
import { CheckStep } from '@/modules/exam-notice-upload/components/check-step'
import { PositionStep } from '@/modules/exam-notice-upload/components/position-step'
import { SendStep } from '@/modules/exam-notice-upload/components/send-step'
import {
  type UploadStep,
  UploadSteps,
  uploadSteps,
} from '@/modules/exam-notice-upload/components/upload-steps'
import { useFocusOnStep } from '@/modules/exam-notice-upload/hooks/use-focus-on-step'
import type { AddedExamNoticeResponse } from '@repo/api-types'
import { getExamNoticeDraftOptions } from '@repo/api-types/react-query'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'
import { useState } from 'react'

export const Route = createFileRoute('/_authed/exam-notices/new')({ component: NewExamNoticePage })

function NewExamNoticePage() {
  const queryClient = useQueryClient()
  const [added, setAdded] = useState<AddedExamNoticeResponse | null>(null)
  const [chosenStep, setChosenStep] = useState<UploadStep | null>(null)
  const { data, error, isPending } = useQuery({
    ...getExamNoticeDraftOptions(),
    enabled: !added,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
  })
  const draft = error?.status === HttpStatusCodes.NOT_FOUND ? null : data
  const review = draft?.review
  const serverStep: UploadStep = !draft ? 'send' : review ? 'check' : 'position'
  const step = chosenStep === 'position' && !draft ? serverStep : (chosenStep ?? serverStep)
  const isLoading = !added && isPending
  const headingRef = useFocusOnStep(isLoading ? undefined : step)

  if (isLoading) return <PageLoading />
  if (!added && error && error.status !== HttpStatusCodes.NOT_FOUND && !data) return <PageError />

  function finish(notice: AddedExamNoticeResponse) {
    setAdded(notice)
    queryClient.removeQueries({ queryKey: getExamNoticeDraftOptions().queryKey })
  }

  return (
    <div className="mx-auto max-w-3xl space-y-6">
      <div className="space-y-3">
        <BackLink to="/exam-notices">Todos os editais</BackLink>
        <PageHeader
          title="Adicionar edital"
          description="Envie o PDF e veja o que você já estuda que cai nessa prova também."
        />
      </div>

      {added ? (
        <AddedNotice notice={added} />
      ) : (
        <>
          <UploadSteps current={step} />
          <h2
            ref={headingRef}
            tabIndex={-1}
            className="text-xl font-semibold tracking-tight outline-none"
          >
            {uploadSteps.find((option) => option.step === step)?.title}
          </h2>
          {step === 'send' && (
            <SendStep
              onSent={() => setChosenStep(null)}
              onBack={draft ? () => setChosenStep(null) : undefined}
            />
          )}
          {step === 'position' && draft && (
            <PositionStep
              draft={draft}
              onAnalyzed={() => setChosenStep(null)}
              onSendAnother={() => setChosenStep('send')}
              onBackToCheck={review ? () => setChosenStep(null) : undefined}
            />
          )}
          {review && (
            <div hidden={step !== 'check'}>
              <CheckStep
                key={review.id}
                review={review}
                onAdded={finish}
                onChangePosition={() => setChosenStep('position')}
              />
            </div>
          )}
        </>
      )}
    </div>
  )
}
