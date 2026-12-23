import { places } from '@/common/utils/places'
import { cn } from '@repo/ui/lib/utils'
import { Link, useRouterState } from '@tanstack/react-router'
import type { CSSProperties } from 'react'

const bottomBarPlaces = places.filter(({ isOnlyInSidebar }) => !isOnlyInSidebar)

export function AppNav() {
  const activeIndex = useRouterState({
    select: ({ location }) => places.findIndex(({ to }) => location.pathname.startsWith(to)),
  })
  const bottomBarIndex = bottomBarPlaces.findIndex((place) => place === places[activeIndex])

  return (
    <nav
      aria-label="Principal"
      className="surface-deep z-30 grid grid-cols-5 max-lg:fixed max-lg:inset-x-0 max-lg:bottom-0 max-lg:px-1 max-lg:pb-[env(safe-area-inset-bottom)] lg:relative lg:flex lg:flex-col lg:gap-1 lg:bg-transparent"
    >
      <span
        aria-hidden="true"
        style={{ '--place': activeIndex, '--tab': bottomBarIndex } as CSSProperties}
        className={cn(
          'pointer-events-none absolute transition-[translate,opacity] duration-300 ease-out-soft motion-reduce:transition-none',
          'max-lg:top-1 max-lg:left-1 max-lg:h-12 max-lg:w-[calc((100%-0.5rem)/5)] max-lg:translate-x-[calc(var(--tab)*100%)]',
          'lg:inset-x-0 lg:top-0 lg:h-10 lg:translate-y-[calc(var(--place)*(100%+0.25rem))]',
          activeIndex < 0 && 'opacity-0',
          bottomBarIndex < 0 && 'max-lg:opacity-0',
        )}
      >
        <span className="mx-auto block size-full rounded-xl bg-accent max-lg:max-w-18" />
      </span>
      {places.map(({ to, name, icon: Icon, isOnlyInSidebar }) => (
        <Link
          key={to}
          to={to}
          className={cn(
            'group relative flex items-center rounded-xl font-medium transition-colors max-lg:min-h-14 max-lg:flex-col max-lg:justify-center max-lg:gap-1 max-lg:text-xs lg:h-10 lg:gap-3 lg:px-3 lg:text-sm',
            isOnlyInSidebar && 'max-lg:hidden',
          )}
          activeProps={{ className: 'text-foreground' }}
          inactiveProps={{ className: 'text-muted-foreground hover:text-foreground' }}
        >
          <Icon
            aria-hidden="true"
            className="size-5 transition-colors group-aria-[current=page]:text-light lg:size-[18px]"
          />
          {name}
        </Link>
      ))}
    </nav>
  )
}
