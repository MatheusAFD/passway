import { cn } from '@/lib/utils'
import { ChevronRight } from 'lucide-react'
import { AnimatePresence, useReducedMotion } from 'motion/react'
import * as m from 'motion/react-m'
import type { ComponentProps, ReactNode } from 'react'
import { Button } from './button'

interface DisclosureButtonProps extends ComponentProps<'button'> {
  isOpen: boolean
}

export function DisclosureButton(props: DisclosureButtonProps) {
  const { isOpen, className, children, ...rest } = props

  return (
    <Button
      variant="bare"
      size="bare"
      aria-expanded={isOpen}
      className={cn('gap-2 hover:bg-muted', className)}
      {...rest}
    >
      <ChevronRight
        aria-hidden="true"
        className={cn(
          'size-4 shrink-0 text-muted-foreground transition-[rotate] duration-300 ease-out-soft motion-reduce:transition-none',
          isOpen && 'rotate-90',
        )}
      />
      {children}
    </Button>
  )
}

interface DisclosureContentProps {
  id?: string
  isOpen: boolean
  children: ReactNode
}

export function DisclosureContent({ id, isOpen, children }: DisclosureContentProps) {
  const shouldReduceMotion = useReducedMotion()

  return (
    <AnimatePresence initial={false}>
      {isOpen && (
        <m.div
          id={id}
          initial={{ height: 0, opacity: 0 }}
          animate={{ height: 'auto', opacity: 1 }}
          exit={{ height: 0, opacity: 0 }}
          transition={{ duration: shouldReduceMotion ? 0 : 0.3, ease: [0.2, 0.8, 0.2, 1] }}
          className="overflow-clip"
        >
          {children}
        </m.div>
      )}
    </AnimatePresence>
  )
}
