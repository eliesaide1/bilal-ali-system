import type { ReactNode } from 'react'
import { t } from '../shared/i18n'
import BA_BUTTON from './BA_BUTTON'

interface Props {
  title: string
  onClose: () => void
  children: ReactNode
}

export default function BA_MODAL({ title, onClose, children }: Props) {
  return (
    <div className="overlay" onMouseDown={(e) => e.target === e.currentTarget && onClose()}>
      <div className="modal">
        <div className="modal-head">
          <h3>{title}</h3>
          <BA_BUTTON variant="ghost" onClick={onClose} aria-label={t('close')}>
            ✕
          </BA_BUTTON>
        </div>
        {children}
      </div>
    </div>
  )
}
