import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { StudySessionNotFound } from '@/modules/study-session/components/study-session-not-found'
import { StudySessionPage } from '@/modules/study-session/components/study-session-page'
import { getStudySessionOptions } from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/study-plan/sessions/$id')({
  component: SessionPage,
})

function SessionPage() {
  const { id } = Route.useParams()
  const { data: session, isPending, error } = useQuery(getStudySessionOptions({ path: { id } }))

  if (isPending) return <PageLoading />
  if (error?.status === HttpStatusCodes.NOT_FOUND) return <StudySessionNotFound />
  if (error) return <PageError />

  return <StudySessionPage key={id} session={session} />
}
