import type { InputHTMLAttributes, ReactNode, TextareaHTMLAttributes } from 'react'

interface Props extends InputHTMLAttributes<HTMLInputElement> {
  label?: ReactNode
  // Any <input> type, plus 'textarea' and 'checkbox' which get their own layout.
  type?: string
}

export default function BA_INPUT({ label, type = 'text', className = '', ...props }: Props) {
  if (type === 'checkbox') {
    return (
      <label className={`check ${className}`}>
        <input type="checkbox" {...props} />
        <span>{label}</span>
      </label>
    )
  }
  const field = (fieldClass?: string) =>
    type === 'textarea' ? (
      <textarea rows={3} className={fieldClass} {...(props as unknown as TextareaHTMLAttributes<HTMLTextAreaElement>)} />
    ) : (
      <input type={type} className={fieldClass} {...props} />
    )
  if (!label) return field(className)
  return (
    <label className={className}>
      <span>{label}</span>
      {field()}
    </label>
  )
}
