import { LazyMotion, MotionConfig } from 'motion/react'
import type { ReactNode } from 'react'

interface MotionProviderProps {
  children: ReactNode
}

const loadFeatures = () => import('../utils/motion-features').then(({ domMax }) => domMax)

export function MotionProvider({ children }: MotionProviderProps) {
  return (
    <LazyMotion features={loadFeatures} strict>
      <MotionConfig reducedMotion="user">{children}</MotionConfig>
    </LazyMotion>
  )
}
