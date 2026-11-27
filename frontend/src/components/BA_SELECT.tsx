import type { SelectHTMLAttributes } from 'react'

export interface SelectOption {
  value: string
  label: string
}

interface Props extends SelectHTMLAttributes<HTMLSelectElement> {
  label?: string
  options: SelectOption[]
  // Adds an empty first choice with this text.
  placeholder?: string
}

export default function BA_SELECT({ label, options, placeholder, className = '', ...props }: Props) {
  const select = (
    <select className={label ? undefined : className} {...props}>
      {placeholder != null && <option value="">{placeholder}</option>}
      {options.map((o) => (
        <option key={o.value} value={o.value}>
          {o.label}
        </option>
      ))}
    </select>
  )
  if (!label) return select
  return (
    <label className={className}>
      <span>{label}</span>
      {select}
    </label>
  )
}
