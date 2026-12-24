import { BackLink } from '@/common/components/back-link'
import { PageHeader } from '@/common/components/page-header'
import { ServedNotices } from '@/modules/study-goal/components/served-notices'
import { SimilarTopics } from '@/modules/study-goal/components/similar-topics'
import { formatDuration } from '@/modules/study-plan/utils/format'
import type { StudySessionDetailsResponse } from '@repo/api-types'
import { describeSession } from '../utils/describe-session'
import { StartedStudySession } from './started-study-session'
import { StudySessionStart } from './study-session-start'

interface StudySessionPageProps {
  session: StudySessionDetailsResponse
}

export function StudySessionPage({ session }: StudySessionPageProps) {
  const { topicName, subjectName, minutes, startedAt, examNoticeSlugs } = session

  return (
    <div className="mx-auto max-w-3xl space-y-6">
      <div className="space-y-3">
        <BackLink to="/dashboard">Voltar para hoje</BackLink>
        <PageHeader
          title={describeSession(session)}
          description={[subjectName, formatDuration(minutes)].filter(Boolean).join(' · ')}
        />
        {topicName && <ServedNotices slugs={examNoticeSlugs} className="text-sm" />}
        {topicName && <SimilarTopics similarTopics={session.similarTopics} className="text-sm" />}
      </div>
      {startedAt ? (
        <StartedStudySession session={session} />
      ) : (
        <StudySessionStart session={session} />
      )}
    </div>
  )
}
