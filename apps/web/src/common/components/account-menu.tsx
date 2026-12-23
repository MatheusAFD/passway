import { useThemeChoice } from '@/common/hooks/use-theme-choice'
import { type ThemeChoice, themeChoices } from '@/common/utils/theme'
import { ChevronsUpDown } from '@repo/ui/components/icons'
import {
  Menu,
  MenuContent,
  MenuGroup,
  MenuItem,
  MenuRadioItem,
  MenuTrigger,
  menuItemClassName,
} from '@repo/ui/components/menu'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'

interface AccountMenuProps {
  email: string
  onSignOut: () => Promise<string | null>
}

const themeNames: Record<ThemeChoice, string> = {
  system: 'Igual ao do sistema',
  light: 'Claro',
  dark: 'Escuro',
}

export function AccountMenu({ email, onSignOut }: AccountMenuProps) {
  const { choice, setChoice } = useThemeChoice()
  const [error, setError] = useState<string | null>(null)

  return (
    <Menu>
      <MenuTrigger
        aria-label="Sua conta"
        className="flex h-11 items-center gap-2.5 rounded-lg px-1.5 text-left hover:bg-accent lg:w-full"
      >
        <span
          aria-hidden="true"
          className="flex size-8 shrink-0 items-center justify-center rounded-full bg-primary-soft text-sm font-semibold text-primary-soft-foreground uppercase"
        >
          {email.charAt(0)}
        </span>
        <span className="min-w-0 flex-1 truncate text-sm max-lg:hidden">{email}</span>
        <ChevronsUpDown
          aria-hidden="true"
          className="size-4 shrink-0 text-muted-foreground max-lg:hidden"
        />
      </MenuTrigger>
      <MenuContent align="end" header={<span className="break-all">{email}</span>}>
        <Link to="/study-plan/routine" role="menuitem" tabIndex={-1} className={menuItemClassName}>
          Rotina
        </Link>
        <Link to="/ai-accounts" role="menuitem" tabIndex={-1} className={menuItemClassName}>
          Conectar IA
        </Link>
        <MenuGroup label="Tema">
          {themeChoices.map((theme) => (
            <MenuRadioItem
              key={theme}
              isChecked={theme === choice}
              keepsOpen
              onClick={() => setChoice(theme)}
            >
              {themeNames[theme]}
            </MenuRadioItem>
          ))}
        </MenuGroup>
        <MenuItem keepsOpen onClick={async () => setError(await onSignOut())}>
          Sair
        </MenuItem>
        {error && (
          <p role="alert" className="max-w-60 px-3 pb-2 text-xs text-destructive">
            {error}
          </p>
        )}
      </MenuContent>
    </Menu>
  )
}
