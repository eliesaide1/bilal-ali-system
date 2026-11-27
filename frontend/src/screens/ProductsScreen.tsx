import { ProductService } from '../shared/sharedservice'
import { t } from '../shared/i18n'
import BA_CRUD from '../components/BA_CRUD'
import type { CrudField } from '../components/BA_CRUD'

// `label` values are translation keys from shared/i18n.
const FIELDS: CrudField[] = [
  { key: 'name', label: 'prod.product', type: 'text', required: true },
  { key: 'price', label: 'prod.sellPrice', type: 'money', required: true },
  { key: 'cost', label: 'prod.cost', type: 'money', ownerOnly: true },
  { key: 'stock', label: 'prod.inStock', type: 'int' },
  { key: 'low_stock_at', label: 'prod.lowStockAt', type: 'int' },
  { key: 'active', label: 'active', type: 'bool' },
]

export default function ProductsScreen({ isOwner }: { isOwner: boolean }) {
  return (
    <BA_CRUD
      title={t('tab.products')}
      service={ProductService}
      fields={FIELDS}
      canEdit={isOwner}
      isOwner={isOwner}
      rowClass={(p) => (p.active && p.stock <= p.low_stock_at ? 'low' : '')}
    />
  )
}
