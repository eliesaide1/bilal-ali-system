import { ClientService } from '../shared/sharedservice'
import { t } from '../shared/i18n'
import BA_CRUD from '../components/BA_CRUD'
import type { CrudField } from '../components/BA_CRUD'

// `label` values are translation keys from shared/i18n.
const FIELDS: CrudField[] = [
  { key: 'name', label: 'name', type: 'text', required: true },
  { key: 'phone', label: 'phone', type: 'text' },
  { key: 'notes', label: 'notes', type: 'textarea' },
]

export default function ClientsScreen({ isOwner }: { isOwner: boolean }) {
  return <BA_CRUD title={t('tab.clients')} service={ClientService} fields={FIELDS} canEdit isOwner={isOwner} />
}
