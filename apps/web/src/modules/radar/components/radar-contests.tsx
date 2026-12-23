import { useFocusAfterChange } from '@/common/hooks/use-focus-after-change'
import { getTodayInSaoPaulo } from '@/modules/study-plan/utils/routine'
import type { ContestDecision, RadarContestResponse, RadarResponse } from '@repo/api-types'
import { AnimatePresence } from 'motion/react'
import { useState } from 'react'
import { useDecideOnContest } from '../hooks/use-decide-on-contest'
import { findNeighbour, getContestHeadingId, groupContests } from '../utils/contests'
import { describeMove } from '../utils/format'
import { DismissedContests } from './dismissed-contests'
import { FoundContests } from './found-contests'
import { InterestedContests } from './interested-contests'

interface RadarContestsProps {
  radar: RadarResponse
  isSearching: boolean
}

export function RadarContests({
  radar: { contests, searchedAt },
  isSearching,
}: RadarContestsProps) {
  const headingRef = useFocusAfterChange<HTMLHeadingElement>(isSearching)
  const { decide, failedIds } = useDecideOnContest()
  const [lastMove, setLastMove] = useState('')
  const { interested, found, dismissed } = groupContests(contests)

  function move(
    group: RadarContestResponse[],
    contest: RadarContestResponse,
    decision: ContestDecision | null,
  ) {
    const neighbour = findNeighbour(group, contest.id)
    const nextHeading = neighbour
      ? document.getElementById(getContestHeadingId(neighbour))
      : headingRef.current
    nextHeading?.focus({ preventScroll: true })
    setLastMove(describeMove(contest, decision))
    decide({ contest, decision })
  }

  const listProps = { today: getTodayInSaoPaulo(), failedIds }

  return (
    <div>
      <output className="sr-only">{lastMove}</output>
      <AnimatePresence initial={false}>
        {interested.length > 0 && (
          <InterestedContests
            key="interested"
            {...listProps}
            contests={interested}
            onDecide={(contest, decision) => move(interested, contest, decision)}
          />
        )}
      </AnimatePresence>
      {(searchedAt || !isSearching) && (
        <FoundContests
          {...listProps}
          headingRef={headingRef}
          searchedAt={searchedAt}
          hasDecided={interested.length + dismissed.length > 0}
          contests={found}
          onDecide={(contest, decision) => move(found, contest, decision)}
        />
      )}
      <DismissedContests
        {...listProps}
        contests={dismissed}
        onDecide={(contest, decision) => move(dismissed, contest, decision)}
      />
    </div>
  )
}
