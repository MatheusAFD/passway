export const themeChoices = ['system', 'light', 'dark'] as const

export type ThemeChoice = (typeof themeChoices)[number]

const STORAGE_KEY = 'passway:theme'
const CHANGE_EVENT = 'passway:theme'

export const themeScript = `(() => {
  const darkSystem = matchMedia('(prefers-color-scheme: dark)')
  const apply = () => {
    let choice = null
    try {
      choice = localStorage.getItem('${STORAGE_KEY}')
    } catch {}
    const isDark = choice === 'dark' || (choice !== 'light' && darkSystem.matches)
    document.documentElement.classList.toggle('dark', isDark)
  }
  apply()
  darkSystem.addEventListener('change', apply)
  addEventListener('storage', apply)
  addEventListener('${CHANGE_EVENT}', apply)
})()`

export function readThemeChoice(): ThemeChoice {
  try {
    const saved = localStorage.getItem(STORAGE_KEY)
    return themeChoices.find((choice) => choice === saved) ?? 'system'
  } catch {
    return 'system'
  }
}

export function saveThemeChoice(choice: ThemeChoice) {
  try {
    if (choice === 'system') localStorage.removeItem(STORAGE_KEY)
    else localStorage.setItem(STORAGE_KEY, choice)
  } catch {
    return
  }
  window.dispatchEvent(new Event(CHANGE_EVENT))
}

export function subscribeToTheme(onChange: () => void) {
  window.addEventListener('storage', onChange)
  window.addEventListener(CHANGE_EVENT, onChange)
  return () => {
    window.removeEventListener('storage', onChange)
    window.removeEventListener(CHANGE_EVENT, onChange)
  }
}
