import { SALON_NAME } from '../shared/config'
import { money } from '../shared/helpers'
import { t } from '../shared/i18n'
import type { Sale } from '../shared/types'
import BA_TABLE from './BA_TABLE'

// Printable receipt for a completed sale (the print stylesheet shows only this).
export default function BA_RECEIPT({ sale }: { sale: Sale }) {
  return (
    <div className="receipt">
      <h3>{SALON_NAME}</h3>
      <p>
        {t('receipt.number', { n: sale.number })} · <bdi>{sale.created_at}</bdi>
        <br />
        {t('client')}: {sale.client_id ? sale.client_name : t('walkIn')}
        {sale.stylist_name && (
          <>
            <br />
            {t('stylist')}: {sale.stylist_name}
          </>
        )}
      </p>
      <BA_TABLE
        bare
        className="lines"
        rows={sale.items.map((i, n) => ({
          key: n,
          cells: [i.qty > 1 ? `${i.name} × ${i.qty}` : i.name, { className: 'num', content: money(i.unit_price * i.qty) }],
        }))}
      />
      <div className="totals">
        <div>
          <span>{t('subtotal')}</span>
          <span>{money(sale.subtotal)}</span>
        </div>
        {sale.discount > 0 && (
          <div>
            <span>{t('discount')}</span>
            <span>−{money(sale.discount)}</span>
          </div>
        )}
        <div className="grand">
          <span>
            {t('total')} ({t('pay.' + sale.payment_method)})
          </span>
          <span>{money(sale.total)}</span>
        </div>
      </div>
      <p className="thanks">{t('receipt.thanks')}</p>
    </div>
  )
}
