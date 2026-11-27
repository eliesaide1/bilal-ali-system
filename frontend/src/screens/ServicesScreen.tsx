import { ServiceService } from '../shared/sharedservice'
import { t } from '../shared/i18n'
import BA_CRUD from '../components/BA_CRUD'
import type { CrudField } from '../components/BA_CRUD'

// `label` values are translation keys from shared/i18n.
const FIELDS: CrudField[] = [
  { key: 'name', label: 'svc.service', type: 'text', required: true },
  { key: 'price', label: 'svc.price', type: 'money', required: true },
  { key: 'duration_min', label: 'svc.minutes', type: 'int' },
  { key: 'active', label: 'active', type: 'bool' },
]

export default function ServicesScreen({ isOwner }: { isOwner: boolean }) {
  return <BA_CRUD title={t('tab.services')} service={ServiceService} fields={FIELDS} canEdit={isOwner} isOwner={isOwner} />
}
