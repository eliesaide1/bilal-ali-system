import type { ButtonHTMLAttributes } from 'react'

interface Props extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: 'primary' | 'ghost' | 'danger'
  size?: 'small' | 'big'
}

export default function BA_BUTTON({ variant = 'primary', size, className = '', type = 'button', children, ...props }: Props) {
  const classes = [variant === 'ghost' ? 'ghost' : variant === 'danger' ? 'ghost danger' : '', size || '', className].filter(Boolean).join(' ')
  return (
    <button type={type} className={classes} {...props}>
      {children}
    </button>
  )
}
