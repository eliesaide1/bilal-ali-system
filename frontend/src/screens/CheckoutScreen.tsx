import { useEffect, useState } from 'react'
import { StylistService, ServiceService, ProductService, ClientService, SaleService } from '../shared/sharedservice'
import { money, toCents, nowLocal } from '../shared/helpers'
import { t } from '../shared/i18n'
import type { CheckoutPrefill, Client, ItemKind, PaymentMethod, Product, Sale, Service, Stylist } from '../shared/types'
import { showAlert } from '../components/BA_ALERT'
import BA_BUTTON from '../components/BA_BUTTON'
import BA_INPUT from '../components/BA_INPUT'
import BA_SELECT from '../components/BA_SELECT'
import BA_SEARCH_SELECT from '../components/BA_SEARCH_SELECT'
import BA_MODAL from '../components/BA_MODAL'
import BA_TABLE from '../components/BA_TABLE'
import BA_CHIPS from '../components/BA_CHIPS'
import BA_CARD from '../components/BA_CARD'
import BA_RECEIPT from '../components/BA_RECEIPT'
import BA_PAGE_HEADER from '../components/BA_PAGE_HEADER'

const PAYMENT_METHODS: PaymentMethod[] = ['cash', 'card', 'other']

interface CartLine {
  kind: ItemKind
  id: string
  name: string
  price: number
  qty: number
}

interface Props {
  prefill: CheckoutPrefill | null // set when coming from a reservation
  onDone: () => void
}

export default function CheckoutScreen({ prefill, onDone }: Props) {
  const [stylists, setStylists] = useState<Stylist[]>([])
  const [services, setServices] = useState<Service[]>([])
  const [products, setProducts] = useState<Product[]>([])
  const [clients, setClients] = useState<Client[]>([])
  const [cart, setCart] = useState<CartLine[]>([])
  const [stylistId, setStylistId] = useState(prefill?.stylist_id || '')
  const [clientId, setClientId] = useState(prefill?.client_id || '')
  const [discount, setDiscount] = useState('')
  const [method, setMethod] = useState<PaymentMethod>('cash')
  const [busy, setBusy] = useState(false)
  const [receipt, setReceipt] = useState<Sale | null>(null)

  useEffect(() => {
    Promise.all([StylistService.list(), ServiceService.list(), ClientService.list(), ProductService.list()])
      .then(([st, sv, cl, pr]) => {
        setStylists(st)
        setServices(sv)
        setClients(cl)
        setProducts(pr)
        if (prefill?.service_ids.length) {
          setCart(sv.filter((s) => prefill.service_ids.includes(s._id)).map((s) => ({ kind: 'service', id: s._id, name: s.name, price: s.price, qty: 1 })))
        }
      })
      .catch(() => {})
  }, [])

  function add(kind: ItemKind, item: { _id: string; name: string; price: number; stock?: number }) {
    const line = cart.find((l) => l.kind === kind && l.id === item._id)
    if (kind === 'product' && (line?.qty || 0) + 1 > (item.stock ?? 0)) return showAlert(t('co.onlyInStock', { n: item.stock ?? 0, name: item.name }))
    setCart(line ? cart.map((l) => (l === line ? { ...l, qty: l.qty + 1 } : l)) : [...cart, { kind, id: item._id, name: item.name, price: item.price, qty: 1 }])
  }
  function more(line: CartLine) {
    if (line.kind === 'service') return add('service', { _id: line.id, name: line.name, price: line.price })
    const product = products.find((p) => p._id === line.id)
    if (product) add('product', product)
  }
  const less = (line: CartLine) => setCart(cart.map((l) => (l === line ? { ...l, qty: l.qty - 1 } : l)).filter((l) => l.qty > 0))

  const subtotal = cart.reduce((sum, l) => sum + l.price * l.qty, 0)
  const discountCents = toCents(discount)
  const total = subtotal - (discountCents || 0)

  async function pay() {
    if (!Number.isFinite(discountCents) || discountCents < 0 || discountCents > subtotal) return showAlert(t('co.discountRange'))
    setBusy(true)
    try {
      const sale = await SaleService.create({
        items: cart.map((l) => ({ kind: l.kind, id: l.id, qty: l.qty })),
        stylist_id: stylistId || null,
        client_id: clientId || null,
        reservation_id: prefill?.reservation_id || null,
        discount: discountCents,
        payment_method: method,
        created_at: nowLocal(),
      })
      setReceipt(sale)
      ProductService.list().then(setProducts).catch(() => {})
    } catch {
      // BA_ALERT already showed the backend error.
    } finally {
      setBusy(false)
    }
  }

  function closeReceipt() {
    setReceipt(null)
    setCart([])
    setDiscount('')
    setStylistId('')
    setClientId('')
    setMethod('cash')
    onDone()
  }

  const activeServices = services.filter((s) => s.active)
  const activeProducts = products.filter((p) => p.active)

  return (
    <section>
      <BA_PAGE_HEADER title={t('tab.checkout')}>{prefill && <span className="badge booked">{t('co.fromReservation')}</span>}</BA_PAGE_HEADER>
      <div className="checkout">
        <div>
          <h3>{t('tab.services')}</h3>
          <div className="catalog">
            {activeServices.map((s) => (
              <BA_BUTTON key={s._id} className="tile" onClick={() => add('service', s)}>
                <span>{s.name}</span>
                <strong>{money(s.price)}</strong>
              </BA_BUTTON>
            ))}
            {!activeServices.length && <p className="muted">{t('co.noServices')}</p>}
          </div>
          <h3>{t('tab.products')}</h3>
          <div className="catalog">
            {activeProducts.map((p) => (
              <BA_BUTTON key={p._id} className="tile" disabled={p.stock < 1} onClick={() => add('product', p)}>
                <span>{p.name}</span>
                <strong>{money(p.price)}</strong>
                <small className={p.stock <= p.low_stock_at ? 'warn' : 'muted'}>{t('co.inStock', { n: p.stock })}</small>
              </BA_BUTTON>
            ))}
            {!activeProducts.length && <p className="muted">{t('co.noProducts')}</p>}
          </div>
        </div>

        <BA_CARD title={t('co.bill')} className="bill">
          <div className="form">
            <BA_SEARCH_SELECT
              label={t('client')}
              value={clientId}
              onChange={setClientId}
              placeholder={t('walkIn')}
              options={clients.map((c) => ({ value: c._id, label: c.phone ? `${c.name} · ${c.phone}` : c.name }))}
            />
            <BA_SELECT
              label={t('stylist')}
              value={stylistId}
              onChange={(e) => setStylistId(e.target.value)}
              placeholder={t('co.noStylist')}
              options={stylists.filter((s) => s.active || s._id === stylistId).map((s) => ({ value: s._id, label: s.name }))}
            />
          </div>
          <BA_TABLE
            bare
            className="lines"
            empty={t('co.tapToAdd')}
            rows={cart.map((l) => ({
              key: l.kind + l.id,
              cells: [
                l.name,
                {
                  className: 'qty',
                  content: (
                    <>
                      <BA_BUTTON variant="ghost" size="small" onClick={() => less(l)} aria-label={t('co.less')}>
                        −
                      </BA_BUTTON>
                      {l.qty}
                      <BA_BUTTON variant="ghost" size="small" onClick={() => more(l)} aria-label={t('co.more')}>
                        +
                      </BA_BUTTON>
                    </>
                  ),
                },
                { className: 'num', content: money(l.price * l.qty) },
              ],
            }))}
          />
          <div className="totals">
            <div>
              <span>{t('subtotal')}</span>
              <span>{money(subtotal)}</span>
            </div>
            <div>
              <span>{t('discount')}</span>
              <BA_INPUT type="number" min="0" step="0.01" placeholder="0.00" value={discount} onChange={(e) => setDiscount(e.target.value)} aria-label={t('discount')} />
            </div>
            <div className="grand">
              <span>{t('total')}</span>
              <span>{money(total)}</span>
            </div>
          </div>
          <BA_CHIPS options={PAYMENT_METHODS.map((m) => ({ value: m, label: t('pay.' + m) }))} value={method} onToggle={setMethod} />
          <BA_BUTTON size="big" disabled={!cart.length || busy} onClick={pay}>
            {busy ? t('co.saving') : t('co.complete', { total: money(total) })}
          </BA_BUTTON>
        </BA_CARD>
      </div>

      {receipt && (
        <BA_MODAL title={t('co.completed')} onClose={closeReceipt}>
          <BA_RECEIPT sale={receipt} />
          <div className="form-actions">
            <BA_BUTTON variant="ghost" onClick={() => window.print()}>
              {t('co.print')}
            </BA_BUTTON>
            <BA_BUTTON onClick={closeReceipt}>{t('co.newSale')}</BA_BUTTON>
          </div>
        </BA_MODAL>
      )}
    </section>
  )
}
