import { useReducedMotion } from 'motion/react'

const closed = { height: 0, opacity: 0, overflow: 'clip' }

export function useCollapse() {
  const shouldReduceMotion = useReducedMotion()

  return {
    initial: closed,
    animate: { height: 'auto', opacity: 1, transitionEnd: { overflow: 'visible' } },
    exit: closed,
    transition: { duration: shouldReduceMotion ? 0 : 0.3, ease: [0.2, 0.8, 0.2, 1] as const },
  }
}
