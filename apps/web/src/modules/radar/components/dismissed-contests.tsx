import { Card } from '@repo/ui/components/card'
import { DisclosureButton, DisclosureContent } from '@repo/ui/components/disclosure'
import { AnimatePresence } from 'motion/react'
import * as m from 'motion/react-m'
import { useId, useState } from 'react'
import { useCollapse } from '../hooks/use-collapse'
import { ContestList, type ContestListProps } from './contest-list'

export function DismissedContests(props: ContestListProps) {
  const headingId = useId()
  const listId = useId()
  const collapse = useCollapse()
  const [isOpen, setIsOpen] = useState(false)
  const count = props.contests.length

  return (
    <AnimatePresence initial={false}>
      {count > 0 && (
        <m.section aria-labelledby={headingId} {...collapse}>
          <div className="pt-8">
            <Card className="overflow-hidden">
              <h2 id={headingId}>
                <DisclosureButton
                  isOpen={isOpen}
                  aria-controls={listId}
                  onClick={() => setIsOpen(!isOpen)}
                  className="min-h-14 w-full gap-3 rounded-none px-5 font-medium -outline-offset-2"
                >
                  {`Dispensados (${count})`}
                </DisclosureButton>
              </h2>
              <DisclosureContent id={listId} isOpen={isOpen}>
                <div className="border-t bg-muted/50">
                  <ContestList {...props} />
                </div>
              </DisclosureContent>
            </Card>
          </div>
        </m.section>
      )}
    </AnimatePresence>
  )
}
