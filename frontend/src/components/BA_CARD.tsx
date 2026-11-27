import type { ReactNode } from 'react'

interface Props {
  title?: string
  // With `label` and `value` the card renders as a statistic tile.
  label?: string
  value?: ReactNode
  className?: string
  children?: ReactNode
}

export default function BA_CARD({ title, label, value, className = '', children }: Props) {
  return (
    <div className={`card ${className}`}>
      {title && <h3>{title}</h3>}
      {label && <span>{label}</span>}
      {value != null && <strong>{value}</strong>}
      {children}
    </div>
  )
}
