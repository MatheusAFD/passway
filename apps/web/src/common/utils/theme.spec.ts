import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { readThemeChoice, saveThemeChoice, subscribeToTheme, themeScript } from './theme'

class FakeSystem extends EventTarget {
  matches = false

  switchTo(isDark: boolean) {
    this.matches = isDark
    this.dispatchEvent(new Event('change'))
  }
}

describe('theme', () => {
  let system: FakeSystem
  let classes: Set<string>
  let saved: Map<string, string>

  beforeEach(() => {
    const page = new EventTarget()
    system = new FakeSystem()
    classes = new Set()
    saved = new Map()

    vi.stubGlobal('window', page)
    vi.stubGlobal('addEventListener', page.addEventListener.bind(page))
    vi.stubGlobal('matchMedia', () => system)
    vi.stubGlobal('localStorage', {
      getItem: (key: string) => saved.get(key) ?? null,
      setItem: (key: string, value: string) => saved.set(key, value),
      removeItem: (key: string) => saved.delete(key),
    })
    vi.stubGlobal('document', {
      documentElement: {
        classList: {
          toggle: (name: string, isOn: boolean) =>
            isOn ? classes.add(name) : classes.delete(name),
        },
      },
    })
  })

  afterEach(() => vi.unstubAllGlobals())

  const runScript = () => new Function(themeScript)()

  it('follows the system until the person chooses', () => {
    system.matches = true
    runScript()
    expect(classes.has('dark')).toBe(true)

    system.switchTo(false)
    expect(classes.has('dark')).toBe(false)
  })

  it.each([
    { choice: 'dark', isSystemDark: false, isDark: true },
    { choice: 'light', isSystemDark: true, isDark: false },
  ] as const)('keeps $choice whatever the system says', ({ choice, isSystemDark, isDark }) => {
    system.matches = isSystemDark
    runScript()

    saveThemeChoice(choice)
    expect(classes.has('dark')).toBe(isDark)

    system.switchTo(isSystemDark)
    expect(classes.has('dark')).toBe(isDark)
    expect(readThemeChoice()).toBe(choice)
  })

  it('goes back to the system and tells who is listening', () => {
    system.matches = true
    runScript()
    saveThemeChoice('light')
    const onChange = vi.fn()
    const stop = subscribeToTheme(onChange)

    saveThemeChoice('system')

    expect(onChange).toHaveBeenCalledOnce()
    expect(readThemeChoice()).toBe('system')
    expect(classes.has('dark')).toBe(true)
    stop()
  })

  it('ignores an unknown saved value', () => {
    saveThemeChoice('dark')
    for (const key of saved.keys()) saved.set(key, 'sepia')

    expect(readThemeChoice()).toBe('system')
  })

  it('follows the system when nothing can be saved', () => {
    vi.stubGlobal('localStorage', {
      getItem: () => {
        throw new Error('blocked')
      },
    })
    system.matches = true

    runScript()

    expect(classes.has('dark')).toBe(true)
    expect(readThemeChoice()).toBe('system')
  })
})
