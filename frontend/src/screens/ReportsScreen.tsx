import { useEffect, useState } from 'react'
import { ReportService } from '../shared/sharedservice'
import { money, today } from '../shared/helpers'
import { t } from '../shared/i18n'
import type { Report } from '../shared/types'
import BA_BUTTON from '../components/BA_BUTTON'
import BA_INPUT from '../components/BA_INPUT'
import BA_TABLE from '../components/BA_TABLE'
import BA_CARD from '../components/BA_CARD'
import BA_PAGE_HEADER from '../components/BA_PAGE_HEADER'

const monthStart = () => today().slice(0, 8) + '01'

export default function ReportsScreen() {
  const [from, setFrom] = useState(monthStart())
  const [to, setTo] = useState(today())
  const [data, setData] = useState<Report | null>(null)

  useEffect(() => {
    if (!from || !to) return
    ReportService.get(from, to).then(setData).catch(() => {})
  }, [from, to])

  const EMPTY = t('rep.nothing')
  const range = (a: string, b: string) => {
    setFrom(a)
    setTo(b)
  }

  return (
    <section>
      <BA_PAGE_HEADER title={t('tab.reports')}>
        <BA_INPUT type="date" value={from} onChange={(e) => setFrom(e.target.value)} aria-label={t('rep.from')} />
        <span className="muted">{t('to')}</span>
        <BA_INPUT type="date" value={to} onChange={(e) => setTo(e.target.value)} aria-label={t('to')} />
        <BA_BUTTON variant="ghost" size="small" onClick={() => range(today(), today())}>
          {t('today')}
        </BA_BUTTON>
        <BA_BUTTON variant="ghost" size="small" onClick={() => range(monthStart(), today())}>
          {t('rep.thisMonth')}
        </BA_BUTTON>
      </BA_PAGE_HEADER>

      {data && (
        <>
          <div className="cards stats">
            <BA_CARD label={t('rep.income')} value={money(data.totals.revenue)} />
            <BA_CARD label={t('rep.sales')} value={data.totals.sales} />
            <BA_CARD label={t('tab.services')} value={money(data.totals.services)} />
            <BA_CARD label={t('tab.products')} value={money(data.totals.products)} />
            <BA_CARD label={t('rep.discountsGiven')} value={money(data.totals.discounts)} />
            {Object.entries(data.byMethod).map(([m, v]) => (
              <BA_CARD key={m} label={t('rep.paidBy', { method: t('pay.' + m) })} value={money(v ?? 0)} />
            ))}
          </div>

          <h3>{t('tab.stylists')}</h3>
          <BA_TABLE
            head={[t('stylist'), t('rep.clients'), t('tab.services'), t('tab.products'), t('rep.commission')]}
            empty={EMPTY}
            rows={data.byStylist.map((s) => ({ cells: [s.name === 'No stylist' ? t('rep.noStylist') : s.name, s.clients, money(s.services), money(s.products), `${money(s.commission)} (${s.commission_pct}%)`] }))}
          />

          <h3>{t('rep.whatSold')}</h3>
          <BA_TABLE
            head={[t('rep.item'), t('rep.type'), t('rep.qty'), t('rep.income')]}
            empty={EMPTY}
            rows={data.byItem.map((i) => ({ cells: [i.name, t('kind.' + i.kind), i.qty, money(i.revenue)] }))}
          />

          <h3>{t('rep.incomeByDay')}</h3>
          <BA_TABLE head={[t('date'), t('rep.income')]} empty={EMPTY} rows={data.byDay.map((d) => ({ cells: [d.date, money(d.revenue)] }))} />

          {data.lowStock.length > 0 && (
            <>
              <h3>{t('rep.lowStock')}</h3>
              <BA_TABLE head={[t('prod.product'), t('prod.inStock'), t('rep.alertAt')]} rows={data.lowStock.map((p) => ({ key: p._id, cells: [p.name, p.stock, p.low_stock_at] }))} />
            </>
          )}

          <h3>{t('rep.sales')}</h3>
          <BA_TABLE
            head={['#', t('rep.when'), t('client'), t('stylist'), t('rep.items'), t('rep.paid'), t('total')]}
            empty={EMPTY}
            rows={data.sales.map((s) => ({
              key: s._id,
              cells: [
                s.number,
                <bdi>{s.created_at}</bdi>,
                s.client_id ? s.client_name : t('walkIn'),
                s.stylist_name,
                s.items.map((i) => (i.qty > 1 ? `${i.name} × ${i.qty}` : i.name)).join(', '),
                t('pay.' + s.payment_method),
                money(s.total),
              ],
            }))}
          />
        </>
      )}
    </section>
  )
}
