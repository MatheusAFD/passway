import { useRouterState } from '@tanstack/react-router'
import { type RefObject, useEffect, useRef } from 'react'

export function useFocusOnNavigation(target: RefObject<HTMLElement | null>) {
  const pathname = useRouterState({ select: (state) => state.resolvedLocation?.pathname })
  const lastPathname = useRef(pathname)

  useEffect(() => {
    const isFirstPage = !lastPathname.current
    if (pathname === lastPathname.current) return
    lastPathname.current = pathname
    if (isFirstPage || document.activeElement !== document.body) return
    target.current?.focus({ preventScroll: true })
  }, [pathname, target])
}
