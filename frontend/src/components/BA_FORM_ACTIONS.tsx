import { t } from '../shared/i18n'
import BA_BUTTON from './BA_BUTTON'

interface Props {
  onCancel: () => void
  cancelLabel?: string
  submitLabel?: string
  busy?: boolean
}

// The Cancel / Save pair at the bottom of a form.
export default function BA_FORM_ACTIONS({ onCancel, cancelLabel = t('cancel'), submitLabel = t('save'), busy = false }: Props) {
  return (
    <div className="form-actions">
      <BA_BUTTON variant="ghost" onClick={onCancel}>
        {cancelLabel}
      </BA_BUTTON>
      <BA_BUTTON type="submit" disabled={busy}>
        {submitLabel}
      </BA_BUTTON>
    </div>
  )
}
