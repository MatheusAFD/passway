import { places } from '@/common/utils/places'
import { Link } from '@tanstack/react-router'

export function AppNav() {
  return (
    <nav
      aria-label="Principal"
      className="z-30 grid grid-cols-5 max-lg:fixed max-lg:inset-x-0 max-lg:bottom-0 max-lg:border-t max-lg:bg-card max-lg:px-1 max-lg:pb-[env(safe-area-inset-bottom)] lg:flex lg:flex-col lg:gap-0.5"
    >
      {places.map(({ to, name, icon: Icon }) => (
        <Link
          key={to}
          to={to}
          className="flex items-center rounded-lg font-medium transition-colors max-lg:min-h-14 max-lg:flex-col max-lg:justify-center max-lg:gap-1 max-lg:text-xs lg:h-9 lg:gap-2.5 lg:px-2.5 lg:text-sm"
          activeProps={{
            className: 'text-primary lg:bg-primary-soft lg:text-primary-soft-foreground',
          }}
          inactiveProps={{
            className: 'text-muted-foreground hover:text-foreground lg:hover:bg-accent',
          }}
        >
          <Icon aria-hidden="true" className="size-5 lg:size-[18px]" />
          {name}
        </Link>
      ))}
    </nav>
  )
}
