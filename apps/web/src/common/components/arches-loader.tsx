import archesLoading from '@/common/animations/arches-loading.json'
import { cn } from '@repo/ui/lib/utils'
import type { AnimationItem } from 'lottie-web'
import { useEffect, useRef } from 'react'

interface ArchesLoaderProps {
  className?: string
}

const STILL_FRAME = 64

export function ArchesLoader({ className }: ArchesLoaderProps) {
  const containerRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    let animation: AnimationItem | undefined
    let hasLeft = false

    async function play() {
      const { default: lottie } = await import('lottie-web/build/player/lottie_light')
      if (hasLeft || !containerRef.current) return
      const isStill = window.matchMedia('(prefers-reduced-motion: reduce)').matches
      animation = lottie.loadAnimation({
        container: containerRef.current,
        renderer: 'svg',
        autoplay: !isStill,
        loop: true,
        animationData: archesLoading,
      })
      if (isStill) animation.goToAndStop(STILL_FRAME, true)
    }

    play()
    return () => {
      hasLeft = true
      animation?.destroy()
    }
  }, [])

  return (
    <div
      ref={containerRef}
      aria-hidden="true"
      className={cn(
        'size-24 [&_.loader-arch_path]:stroke-primary [&_.loader-light_path]:fill-light',
        className,
      )}
    />
  )
}
