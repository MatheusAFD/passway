import { Card } from '@repo/ui/components/card'
import { useIsPresent } from 'motion/react'
import * as m from 'motion/react-m'
import { useId } from 'react'
import { useCollapse } from '../hooks/use-collapse'
import { ContestList, type ContestListProps } from './contest-list'

export function InterestedContests(props: ContestListProps) {
  const headingId = useId()
  const collapse = useCollapse()
  const isPresent = useIsPresent()

  return (
    <m.section aria-labelledby={headingId} {...collapse}>
      <div inert={!isPresent} className="space-y-3 pt-8">
        <h2 id={headingId} className="text-lg font-semibold tracking-tight">
          Seus interesses
        </h2>
        <Card className="overflow-hidden">
          <ContestList {...props} />
        </Card>
      </div>
    </m.section>
  )
}
