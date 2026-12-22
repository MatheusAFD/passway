import { useCallback, useEffect, useRef } from 'react'

const endDistance = 24

export function useFollowEnd() {
  const ref = useRef<HTMLDivElement>(null)
  const isFollowingRef = useRef(true)

  const scrollToEnd = useCallback(() => {
    isFollowingRef.current = true
    ref.current?.scrollTo({ top: ref.current.scrollHeight })
  }, [])

  useEffect(() => {
    const element = ref.current
    if (!element) return

    const rememberPosition = () => {
      const distance = element.scrollHeight - element.scrollTop - element.clientHeight
      isFollowingRef.current = distance <= endDistance
    }
    const observer = new MutationObserver(() => {
      if (isFollowingRef.current) scrollToEnd()
    })

    scrollToEnd()
    element.addEventListener('scroll', rememberPosition)
    observer.observe(element, { childList: true, characterData: true, subtree: true })
    return () => {
      element.removeEventListener('scroll', rememberPosition)
      observer.disconnect()
    }
  }, [scrollToEnd])

  return { ref, scrollToEnd }
}
