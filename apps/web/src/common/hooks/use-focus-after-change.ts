import { useEffect, useRef } from 'react'

export function useFocusAfterChange<T extends HTMLElement>(value: boolean | undefined) {
  const ref = useRef<T>(null)
  const lastValue = useRef(value)

  useEffect(() => {
    const isFirstValue = lastValue.current === undefined
    if (value === lastValue.current) return
    lastValue.current = value
    if (isFirstValue || document.activeElement !== document.body) return
    ref.current?.focus({ preventScroll: true })
  }, [value])

  return ref
}
