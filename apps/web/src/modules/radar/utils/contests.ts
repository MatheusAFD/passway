import type { ContestDecision, RadarContestResponse, RadarResponse } from '@repo/api-types'

export function groupContests(contests: RadarContestResponse[]) {
  return {
    interested: contests.filter(({ decision }) => decision === 'Interested'),
    found: contests.filter(
      ({ decision, isRegistrationOver }) => decision === null && !isRegistrationOver,
    ),
    dismissed: contests.filter(({ decision }) => decision === 'Dismissed'),
  }
}

export function findNeighbour(
  contests: RadarContestResponse[],
  id: string,
): RadarContestResponse | undefined {
  const index = contests.findIndex((contest) => contest.id === id)
  return contests[index + 1] ?? contests[index - 1]
}

export function setDecision(
  radar: RadarResponse,
  id: string,
  decision: ContestDecision | null,
): RadarResponse {
  return {
    ...radar,
    contests: radar.contests.map((contest) =>
      contest.id === id ? { ...contest, decision } : contest,
    ),
  }
}

export function getContestHeadingId({ id }: Pick<RadarContestResponse, 'id'>): string {
  return `contest-${id}`
}
