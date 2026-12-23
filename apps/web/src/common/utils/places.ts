import {
  BookOpen,
  CalendarDays,
  FileText,
  House,
  type LucideIcon,
  Radar,
  Timer,
} from '@repo/ui/components/icons'
import type { LinkProps } from '@tanstack/react-router'

interface Place {
  to: NonNullable<LinkProps['to']>
  name: string
  icon: LucideIcon
  isOnlyInSidebar?: boolean
}

export const places: Place[] = [
  { to: '/dashboard', name: 'Hoje', icon: House },
  { to: '/study-plan', name: 'Semana', icon: CalendarDays },
  { to: '/practice', name: 'Praticar', icon: BookOpen },
  { to: '/mock-exams', name: 'Simulados', icon: Timer },
  { to: '/exam-notices', name: 'Editais', icon: FileText },
  { to: '/radar', name: 'Radar', icon: Radar, isOnlyInSidebar: true },
]
