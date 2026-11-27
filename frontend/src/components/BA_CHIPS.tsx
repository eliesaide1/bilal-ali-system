import BA_BUTTON from './BA_BUTTON'

interface Props<T extends string> {
  options: { value: T; label: string }[]
  // One selected value, or an array when several can be selected.
  value: T | T[]
  onToggle: (value: T) => void
  empty?: string
}

export default function BA_CHIPS<T extends string>({ options, value, onToggle, empty }: Props<T>) {
  const isOn = (v: T) => (Array.isArray(value) ? value.includes(v) : value === v)
  return (
    <div className="chips">
      {options.map((o) => (
        <BA_BUTTON key={o.value} className={isOn(o.value) ? 'chip on' : 'chip'} onClick={() => onToggle(o.value)}>
          {o.label}
        </BA_BUTTON>
      ))}
      {!options.length && empty && <span className="muted">{empty}</span>}
    </div>
  )
}
