import { cn } from '@/lib/utils'
import { Check } from 'lucide-react'
import {
  type ComponentProps,
  type KeyboardEvent,
  type MouseEvent,
  type ReactNode,
  type RefObject,
  createContext,
  useCallback,
  useContext,
  useEffect,
  useId,
  useLayoutEffect,
  useMemo,
  useRef,
  useState,
} from 'react'

const VIEWPORT_MARGIN = 8
const TRIGGER_GAP = 4
const TYPEAHEAD_RESET_MS = 500
const ITEM_SELECTOR = '[role^="menuitem"]:not(:disabled)'

interface MenuContextValue {
  menuId: string
  triggerId: string
  isOpen: boolean
  setIsOpen: (isOpen: boolean) => void
  triggerRef: RefObject<HTMLButtonElement | null>
  contentRef: RefObject<HTMLDivElement | null>
}

const MenuContext = createContext<MenuContextValue | null>(null)

function useMenu(): MenuContextValue {
  const context = useContext(MenuContext)
  if (!context) throw new Error('Menu parts need a Menu above them')
  return context
}

function getItems(content: HTMLElement | null): HTMLElement[] {
  return content ? [...content.querySelectorAll<HTMLElement>(ITEM_SELECTOR)] : []
}

interface MenuProps {
  children: ReactNode
}

export function Menu(props: MenuProps) {
  const { children } = props
  const [isOpen, setIsOpen] = useState(false)
  const menuId = useId()
  const triggerId = useId()
  const triggerRef = useRef<HTMLButtonElement>(null)
  const contentRef = useRef<HTMLDivElement>(null)
  const value = useMemo(
    () => ({ menuId, triggerId, isOpen, setIsOpen, triggerRef, contentRef }),
    [menuId, triggerId, isOpen],
  )

  return <MenuContext value={value}>{children}</MenuContext>
}

interface MenuTriggerProps extends Omit<ComponentProps<'button'>, 'ref' | 'id'> {}

export function MenuTrigger(props: MenuTriggerProps) {
  const { onClick, onKeyDown, ...rest } = props
  const { menuId, triggerId, isOpen, setIsOpen, triggerRef, contentRef } = useMenu()

  function open(position: 'first' | 'last') {
    contentRef.current?.showPopover()
    setIsOpen(true)
    getItems(contentRef.current)
      .at(position === 'first' ? 0 : -1)
      ?.focus({ preventScroll: true })
  }

  function toggle(event: MouseEvent<HTMLButtonElement>) {
    onClick?.(event)
    if (event.defaultPrevented) return
    event.preventDefault()
    if (contentRef.current?.matches(':popover-open')) contentRef.current.hidePopover()
    else open('first')
  }

  function openWithArrows(event: KeyboardEvent<HTMLButtonElement>) {
    onKeyDown?.(event)
    if (event.key !== 'ArrowDown' && event.key !== 'ArrowUp') return
    event.preventDefault()
    open(event.key === 'ArrowDown' ? 'first' : 'last')
  }

  return (
    <button
      ref={triggerRef}
      id={triggerId}
      type="button"
      popoverTarget={menuId}
      aria-haspopup="menu"
      aria-expanded={isOpen}
      onClick={toggle}
      onKeyDown={openWithArrows}
      {...rest}
    />
  )
}

interface MenuContentProps extends Omit<ComponentProps<'div'>, 'ref' | 'id' | 'role' | 'popover'> {
  align?: 'start' | 'end'
  header?: ReactNode
}

export function MenuContent(props: MenuContentProps) {
  const { align = 'start', header, className, children, ...rest } = props
  const { menuId, triggerId, isOpen, setIsOpen, triggerRef, contentRef } = useMenu()
  const headerId = useId()
  const typed = useRef({ text: '', at: 0 })

  const place = useCallback(() => {
    const trigger = triggerRef.current?.getBoundingClientRect()
    const content = contentRef.current
    if (!trigger || !content) return

    const { offsetWidth: width, offsetHeight: height } = content
    const { clientWidth, clientHeight } = document.documentElement
    const isEnd = align === 'end' || trigger.left + width > clientWidth - VIEWPORT_MARGIN
    const isAbove =
      trigger.bottom + TRIGGER_GAP + height > clientHeight - VIEWPORT_MARGIN &&
      trigger.top > height + TRIGGER_GAP + VIEWPORT_MARGIN
    const left = isEnd ? trigger.right - width : trigger.left

    content.style.left = `${Math.max(VIEWPORT_MARGIN, left)}px`
    content.style.top = `${isAbove ? trigger.top - height - TRIGGER_GAP : trigger.bottom + TRIGGER_GAP}px`
    content.style.transformOrigin = `${isAbove ? 'bottom' : 'top'} ${isEnd ? 'right' : 'left'}`
  }, [align, triggerRef, contentRef])

  useLayoutEffect(() => {
    if (!isOpen) return
    place()
    if (contentRef.current?.contains(document.activeElement)) return
    getItems(contentRef.current)[0]?.focus({ preventScroll: true })
  })

  useEffect(() => {
    if (contentRef.current?.matches(':popover-open')) setIsOpen(true)
  }, [contentRef, setIsOpen])

  useEffect(() => {
    if (!isOpen) return
    window.addEventListener('scroll', place, { capture: true, passive: true })
    window.addEventListener('resize', place)
    return () => {
      window.removeEventListener('scroll', place, { capture: true })
      window.removeEventListener('resize', place)
    }
  }, [isOpen, place])

  function close() {
    contentRef.current?.hidePopover()
  }

  function closeAfterChoice(event: MouseEvent) {
    if (!(event.target instanceof Element)) return
    const item = event.target.closest(ITEM_SELECTOR)
    if (item && !item.hasAttribute('data-keeps-open')) close()
  }

  function findByText(key: string, items: HTMLElement[], current: number) {
    const isFresh = Date.now() - typed.current.at > TYPEAHEAD_RESET_MS
    typed.current = {
      text: (isFresh ? '' : typed.current.text) + key.toLowerCase(),
      at: Date.now(),
    }
    const start = typed.current.text.length === 1 ? current + 1 : current
    return [...items.slice(start), ...items.slice(0, start)].find((item) =>
      item.textContent?.trim().toLowerCase().startsWith(typed.current.text),
    )
  }

  function moveWithKeyboard(event: KeyboardEvent) {
    const items = getItems(contentRef.current)
    const current = items.findIndex((item) => item === document.activeElement)
    const { key } = event

    if (key === 'Tab') return close()
    if (key === ' ' && document.activeElement instanceof HTMLAnchorElement) {
      event.preventDefault()
      return document.activeElement.click()
    }

    const isTyping =
      key.length === 1 && key !== ' ' && !event.ctrlKey && !event.metaKey && !event.altKey
    const next = isTyping
      ? findByText(key, items, current)
      : {
          ArrowDown: items[(current + 1) % items.length],
          ArrowUp: items.at(current - 1),
          Home: items[0],
          End: items.at(-1),
        }[key]
    if (!next) return
    event.preventDefault()
    next.focus()
  }

  return (
    <div
      ref={contentRef}
      id={menuId}
      popover="auto"
      className={cn(
        'fixed inset-auto max-h-[calc(100dvh-1rem)] min-w-[220px] max-w-[calc(100vw-1rem)] animate-pop-in overflow-y-auto rounded-lg border bg-popover p-1 text-popover-foreground shadow-lg',
        className,
      )}
      onToggle={(event) => setIsOpen(event.newState === 'open')}
      onClick={closeAfterChoice}
      onKeyDown={moveWithKeyboard}
      {...rest}
    >
      {header && (
        <div id={headerId} className="px-3 pt-2 pb-1.5 text-xs text-muted-foreground">
          {header}
        </div>
      )}
      <div role="menu" aria-labelledby={triggerId} aria-describedby={header ? headerId : undefined}>
        {children}
      </div>
    </div>
  )
}

export const menuItemClassName =
  'flex min-h-9 w-full items-center gap-2 rounded-md px-3 text-left text-sm text-inherit no-underline hover:bg-accent pointer-coarse:min-h-11 focus-visible:-outline-offset-2 disabled:opacity-60 disabled:hover:bg-transparent'

interface MenuItemProps extends ComponentProps<'button'> {
  keepsOpen?: boolean
}

export function MenuItem(props: MenuItemProps) {
  const { keepsOpen, className, ...rest } = props

  return (
    <button
      type="button"
      role="menuitem"
      tabIndex={-1}
      data-keeps-open={keepsOpen || undefined}
      className={cn(menuItemClassName, className)}
      {...rest}
    />
  )
}

interface MenuRadioItemProps extends MenuItemProps {
  isChecked: boolean
}

export function MenuRadioItem(props: MenuRadioItemProps) {
  const { isChecked, keepsOpen, className, children, ...rest } = props

  return (
    <button
      type="button"
      role="menuitemradio"
      aria-checked={isChecked}
      tabIndex={-1}
      data-keeps-open={keepsOpen || undefined}
      className={cn(menuItemClassName, isChecked && 'font-medium', className)}
      {...rest}
    >
      {children}
      {isChecked && <Check aria-hidden="true" className="ml-auto size-4 text-primary" />}
    </button>
  )
}

interface MenuGroupProps extends Omit<ComponentProps<'div'>, 'role'> {
  label: string
}

export function MenuGroup(props: MenuGroupProps) {
  const { label, className, children, ...rest } = props
  const labelId = useId()

  return (
    // biome-ignore lint/a11y/useSemanticElements: a fieldset is not allowed inside a menu
    <div
      role="group"
      aria-labelledby={labelId}
      className={cn('my-1 border-y py-1', className)}
      {...rest}
    >
      <span id={labelId} className="block px-3 py-1 text-xs text-muted-foreground">
        {label}
      </span>
      {children}
    </div>
  )
}
