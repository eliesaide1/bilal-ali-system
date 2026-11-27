import { addDays, today } from '../shared/helpers'
import { t } from '../shared/i18n'
import BA_BUTTON from './BA_BUTTON'
import BA_INPUT from './BA_INPUT'

interface Props {
  date: string // YYYY-MM-DD
  onChange: (date: string) => void
}

// Date picker with previous-day / next-day / Today shortcuts.
export default function BA_DATE_NAV({ date, onChange }: Props) {
  return (
    <div className="date-nav">
      <BA_BUTTON variant="ghost" size="small" onClick={() => onChange(addDays(date, -1))} aria-label={t('prevDay')}>
        <span className="flip">‹</span>
      </BA_BUTTON>
      <BA_INPUT type="date" value={date} onChange={(e) => e.target.value && onChange(e.target.value)} aria-label={t('date')} />
      <BA_BUTTON variant="ghost" size="small" onClick={() => onChange(addDays(date, 1))} aria-label={t('nextDay')}>
        <span className="flip">›</span>
      </BA_BUTTON>
      {date !== today() && (
        <BA_BUTTON variant="ghost" size="small" onClick={() => onChange(today())}>
          {t('today')}
        </BA_BUTTON>
      )}
    </div>
  )
}
