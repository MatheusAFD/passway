import {
  type ThemeChoice,
  readThemeChoice,
  saveThemeChoice,
  subscribeToTheme,
} from '@/common/utils/theme'
import { useSyncExternalStore } from 'react'

const getServerChoice = (): ThemeChoice => 'system'

export function useThemeChoice() {
  const choice = useSyncExternalStore(subscribeToTheme, readThemeChoice, getServerChoice)

  return { choice, setChoice: saveThemeChoice }
}
