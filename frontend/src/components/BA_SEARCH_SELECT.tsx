import { useEffect, useRef, useState } from 'react'
import type { KeyboardEvent } from 'react'
import { t } from '../shared/i18n'
import type { SelectOption } from './BA_SELECT'

interface Props {
  label?: string
  options: SelectOption[]
  value: string // '' = nothing chosen
  onChange: (value: string) => void
  // Text of the "nothing chosen" choice, always listed first.
  placeholder: string
}

// Ignore case and spaces, so "70123" finds "70 123 456".
const normalize = (text: string) => text.toLowerCase().replace(/\s+/g, '')

// A dropdown with a search box (the "select2" pattern): open it, type to filter, pick.
// Keyboard: arrows move, Enter picks, Escape closes.
export default function BA_SEARCH_SELECT({ label, options, value, onChange, placeholder }: Props) {
  const [open, setOpen] = useState(false)
  const [query, setQuery] = useState('')
  const [active, setActive] = useState(0)
  const root = useRef<HTMLDivElement>(null)
  const toggle = useRef<HTMLButtonElement>(null)

  const q = normalize(query)
  const choices: SelectOption[] = [{ value: '', label: placeholder }, ...options].filter((o) => !q || (o.value !== '' && normalize(o.label).includes(q)))
  const selected = options.find((o) => o.value === value)

  useEffect(() => {
    if (!open) return
    const closeOnOutsideClick = (e: MouseEvent) => {
      if (!root.current?.contains(e.target as Node)) setOpen(false)
    }
    document.addEventListener('mousedown', closeOnOutsideClick)
    return () => document.removeEventListener('mousedown', closeOnOutsideClick)
  }, [open])

  function openPanel() {
    setQuery('')
    setActive(Math.max(0, [{ value: '' }, ...options].findIndex((o) => o.value === value)))
    setOpen(true)
  }

  function choose(option: SelectOption) {
    onChange(option.value)
    setOpen(false)
    toggle.current?.focus()
  }

  function onKeyDown(e: KeyboardEvent<HTMLInputElement>) {
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
      e.preventDefault()
      const step = e.key === 'ArrowDown' ? 1 : -1
      setActive((i) => Math.min(Math.max(i + step, 0), choices.length - 1))
    } else if (e.key === 'Enter') {
      e.preventDefault() // do not submit the surrounding form
      if (choices[active]) choose(choices[active])
    } else if (e.key === 'Escape') {
      e.stopPropagation()
      setOpen(false)
      toggle.current?.focus()
    }
  }

  return (
    <div className="ba-ss" ref={root}>
      {label && <span className="ba-ss-label">{label}</span>}
      <button type="button" ref={toggle} className="ba-ss-toggle" aria-haspopup="listbox" aria-expanded={open} onClick={() => (open ? setOpen(false) : openPanel())}>
        <span className={selected ? '' : 'muted'}>{selected?.label ?? placeholder}</span>
        <span aria-hidden="true">▾</span>
      </button>
      {open && (
        <div className="ba-ss-panel">
          <input
            autoFocus
            placeholder={t('search')}
            aria-label={t('search')}
            value={query}
            onChange={(e) => {
              setQuery(e.target.value)
              setActive(0)
            }}
            onKeyDown={onKeyDown}
          />
          <ul role="listbox">
            {choices.map((o, i) => (
              <li
                key={o.value}
                role="option"
                aria-selected={o.value === value}
                className={`${i === active ? 'active' : ''} ${o.value === value ? 'selected' : ''}`}
                onMouseEnter={() => setActive(i)}
                onMouseDown={(e) => e.preventDefault()} // keep focus in the search box
                onClick={() => choose(o)}
              >
                {o.label}
              </li>
            ))}
            {!choices.length && <li className="none">{t('noMatches')}</li>}
          </ul>
        </div>
      )}
    </div>
  )
}
