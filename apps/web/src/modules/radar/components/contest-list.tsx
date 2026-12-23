import type { ContestDecision, RadarContestResponse } from '@repo/api-types'
import { AnimatePresence } from 'motion/react'
import { getContestHeadingId } from '../utils/contests'
import { ContestRow } from './contest-row'

export interface ContestListProps {
  contests: RadarContestResponse[]
  today: string
  failedIds: string[]
  onDecide: (contest: RadarContestResponse, decision: ContestDecision | null) => void
}

export function ContestList({ contests, today, failedIds, onDecide }: ContestListProps) {
  return (
    <ul className="divide-y">
      <AnimatePresence initial={false}>
        {contests.map((contest) => (
          <ContestRow
            key={contest.id}
            contest={contest}
            headingId={getContestHeadingId(contest)}
            today={today}
            hasFailed={failedIds.includes(contest.id)}
            onDecide={(decision) => onDecide(contest, decision)}
          />
        ))}
      </AnimatePresence>
    </ul>
  )
}
