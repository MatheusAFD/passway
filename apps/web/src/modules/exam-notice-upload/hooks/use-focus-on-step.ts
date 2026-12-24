import { useEffect, useRef } from 'react'

export function useFocusOnStep(step: string | undefined) {
  const ref = useRef<HTMLHeadingElement>(null)
  const lastStep = useRef(step)

  useEffect(() => {
    const previous = lastStep.current
    lastStep.current = step
    if (previous && step && previous !== step) ref.current?.focus()
  }, [step])

  return ref
}
