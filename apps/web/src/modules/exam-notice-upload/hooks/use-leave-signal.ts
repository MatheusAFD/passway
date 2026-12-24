import { useCallback, useEffect, useRef } from 'react'

export function useLeaveSignal() {
  const controllerRef = useRef<AbortController>(null)

  useEffect(() => () => controllerRef.current?.abort(), [])

  return useCallback(() => {
    const controller = new AbortController()
    controllerRef.current = controller
    return controller.signal
  }, [])
}
