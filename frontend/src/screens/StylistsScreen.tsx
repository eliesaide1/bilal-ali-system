import { useEffect, useState } from 'react'
import { StylistService, ClientService, ReservationService } from '../shared/sharedservice'
import { today } from '../shared/helpers'
import { t } from '../shared/i18n'
import type { Client, Reservation, Stylist } from '../shared/types'
import BA_CRUD from '../components/BA_CRUD'
import type { CrudField } from '../components/BA_CRUD'
import BA_CARD from '../components/BA_CARD'
import BA_INPUT from '../components/BA_INPUT'
import BA_PAGE_HEADER from '../components/BA_PAGE_HEADER'

// `label` values are translation keys from shared/i18n.
const FIELDS: CrudField[] = [
  { key: 'name', label: 'name', type: 'text', required: true },
  { key: 'phone', label: 'phone', type: 'text' },
  { key: 'commission_pct', label: 'sty.commission', type: 'int', ownerOnly: true },
  { key: 'active', label: 'active', type: 'bool' },
]

export default function StylistsScreen({ isOwner }: { isOwner: boolean }) {
  const [date, setDate] = useState(today())
  const [stylists, setStylists] = useState<Stylist[]>([])
  const [reservations, setReservations] = useState<Reservation[]>([])
  const [clients, setClients] = useState<Client[]>([])

  useEffect(() => {
    Promise.all([StylistService.list(), ClientService.list(), ReservationService.listByDate(date)])
      .then(([st, cl, rs]) => {
        setStylists(st)
        setClients(cl)
        setReservations(rs)
      })
      .catch(() => {})
  }, [date])

  const clientName = (id: string | null) => clients.find((c) => c._id === id)?.name || t('walkIn')
  const active = stylists.filter((s) => s.active)

  return (
    <>
      <section>
        <BA_PAGE_HEADER title={t('sty.day')}>
          <BA_INPUT type="date" value={date} onChange={(e) => e.target.value && setDate(e.target.value)} aria-label={t('date')} />
        </BA_PAGE_HEADER>
        <div className="cards">
          {active.map((s) => {
            const mine = reservations.filter((r) => r.stylist_id === s._id)
            const booked = mine.filter((r) => r.status === 'booked')
            const done = mine.filter((r) => r.status === 'done')
            return (
              <BA_CARD key={s._id} title={s.name}>
                <div className="stat-row">
                  <div>
                    <strong>{booked.length + done.length}</strong>
                    <span>{t('sty.clients')}</span>
                  </div>
                  <div>
                    <strong>{done.length}</strong>
                    <span>{t('sty.done')}</span>
                  </div>
                  <div>
                    <strong>{booked.length}</strong>
                    <span>{t('sty.waiting')}</span>
                  </div>
                </div>
                <ul className="mini">
                  {booked.map((r) => (
                    <li key={r._id}>
                      <strong>{r.time}</strong> {clientName(r.client_id)}
                    </li>
                  ))}
                  {!booked.length && <li className="muted">{t('sty.noUpcoming')}</li>}
                </ul>
              </BA_CARD>
            )
          })}
          {!active.length && <p className="muted">{t('sty.none')}</p>}
        </div>
      </section>
      <BA_CRUD title={t('tab.stylists')} service={StylistService} fields={FIELDS} canEdit={isOwner} isOwner={isOwner} />
    </>
  )
}
