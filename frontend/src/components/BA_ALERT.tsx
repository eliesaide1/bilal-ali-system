import { useEffect, useState } from 'react'
import { t } from '../shared/i18n'

type AlertType = 'error' | 'info'
interface AlertState {
  message: string
  type: AlertType
  id: number
}

// BA_ALERT is mounted once in App. Anything (including non-React code such as
// ClientProxy) can display a message in it by calling showAlert().
let push: ((alert: AlertState) => void) | null = null

export function showAlert(message: string, type: AlertType = 'error') {
  push?.({ message, type, id: Date.now() })
}

export default function BA_ALERT() {
  const [alert, setAlert] = useState<AlertState | null>(null)

  useEffect(() => {
    push = setAlert
    return () => {
      push = null
    }
  }, [])

  useEffect(() => {
    if (!alert) return
    const timer = setTimeout(() => setAlert(null), 6000)
    return () => clearTimeout(timer)
  }, [alert])

  if (!alert) return null
  return (
    <div className={`ba-alert ${alert.type}`} role="alert">
      <span>{alert.message}</span>
      <button type="button" onClick={() => setAlert(null)} aria-label={t('dismiss')}>
        ✕
      </button>
    </div>
  )
}
