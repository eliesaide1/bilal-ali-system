import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { StylistService, ServiceService, ClientService, ReservationService } from '../shared/sharedservice'
import { today, nextHalfHour } from '../shared/helpers'
import { t } from '../shared/i18n'
import type { CheckoutPrefill, Client, Reservation, Service, Stylist } from '../shared/types'
import BA_BUTTON from '../components/BA_BUTTON'
import BA_INPUT from '../components/BA_INPUT'
import BA_SELECT from '../components/BA_SELECT'
import BA_SEARCH_SELECT from '../components/BA_SEARCH_SELECT'
import BA_MODAL from '../components/BA_MODAL'
import BA_TABLE from '../components/BA_TABLE'
import BA_CHIPS from '../components/BA_CHIPS'
import BA_DATE_NAV from '../components/BA_DATE_NAV'
import BA_PAGE_HEADER from '../components/BA_PAGE_HEADER'
import BA_FORM_ACTIONS from '../components/BA_FORM_ACTIONS'

interface ReservationForm {
  _id?: string
  date: string
  time: string
  stylist_id: string
  client_id: string // '' = walk-in
  newClient: boolean
  client_name: string
  client_phone: string
  service_ids: string[]
  notes: string
}

export default function ReservationsScreen({ onCheckout }: { onCheckout: (prefill: CheckoutPrefill) => void }) {
  const [date, setDate] = useState(today())
  const [rows, setRows] = useState<Reservation[]>([])
  const [stylists, setStylists] = useState<Stylist[]>([])
  const [services, setServices] = useState<Service[]>([])
  const [clients, setClients] = useState<Client[]>([])
  const [filter, setFilter] = useState('')
  const [form, setForm] = useState<ReservationForm | null>(null)

  const loadRows = () => ReservationService.listByDate(date).then(setRows).catch(() => {})
  useEffect(() => {
    Promise.all([StylistService.list(), ServiceService.list(), ClientService.list()])
      .then(([st, sv, cl]) => {
        setStylists(st)
        setServices(sv)
        setClients(cl)
      })
      .catch(() => {})
  }, [])
  useEffect(() => {
    loadRows()
  }, [date])

  const nameOf = (list: { _id: string; name: string }[], id: string | null) => list.find((x) => x._id === id)?.name
  const activeStylists = stylists.filter((s) => s.active)
  const activeServices = services.filter((s) => s.active)
  const clientOptions = clients.map((c) => ({ value: c._id, label: c.phone ? `${c.name} · ${c.phone}` : c.name }))
  const patch = (changes: Partial<ReservationForm>) => setForm((f) => f && { ...f, ...changes })

  function open(row?: Reservation) {
    setForm({
      _id: row?._id,
      date: row?.date ?? date,
      time: row?.time ?? nextHalfHour(),
      stylist_id: row?.stylist_id ?? (filter || activeStylists[0]?._id || ''),
      client_id: row?.client_id ?? '',
      newClient: false,
      client_name: '',
      client_phone: '',
      service_ids: row?.service_ids ?? [],
      notes: row?.notes ?? '',
    })
  }

  async function save(e: FormEvent) {
    e.preventDefault()
    if (!form) return
    try {
      let client_id: string | null = form.client_id || null
      if (form.newClient) {
        const created = await ClientService.create({ name: form.client_name, phone: form.client_phone, notes: '' })
        client_id = created._id
        setClients((list) => [...list, created])
        // If the booking itself fails below, keep the new client selected instead of creating it twice.
        patch({ newClient: false, client_id: created._id })
      }
      const body = { date: form.date, time: form.time, stylist_id: form.stylist_id, client_id, service_ids: form.service_ids, notes: form.notes }
      await (form._id ? ReservationService.update(form._id, body) : ReservationService.create(body))
      setForm(null)
      if (form.date === date) loadRows()
      else setDate(form.date)
    } catch {
      // BA_ALERT already showed the backend error; keep the form open.
    }
  }

  async function setStatus(row: Reservation, status: 'cancelled' | 'no_show') {
    if (!window.confirm(status === 'cancelled' ? t('res.confirmCancel') : t('res.confirmNoShow'))) return
    try {
      await ReservationService.setStatus(row._id, status)
      loadRows()
    } catch {
      // shown by BA_ALERT
    }
  }

  const toggleService = (id: string) =>
    setForm((f) => f && { ...f, service_ids: f.service_ids.includes(id) ? f.service_ids.filter((x) => x !== id) : [...f.service_ids, id] })

  const visible = filter ? rows.filter((r) => r.stylist_id === filter) : rows

  return (
    <section>
      <BA_PAGE_HEADER title={t('tab.reservations')}>
        <BA_DATE_NAV date={date} onChange={setDate} />
        <BA_SELECT
          value={filter}
          onChange={(e) => setFilter(e.target.value)}
          placeholder={t('res.allStylists')}
          options={stylists.map((s) => ({ value: s._id, label: s.name }))}
          aria-label={t('res.filterByStylist')}
        />
        <BA_BUTTON onClick={() => open()} disabled={!activeStylists.length}>
          {t('res.new')}
        </BA_BUTTON>
      </BA_PAGE_HEADER>
      {!activeStylists.length && <p className="muted">{t('res.addStylistFirst')}</p>}

      <BA_TABLE
        head={[t('res.time'), t('client'), t('stylist'), t('tab.services'), t('res.status'), '']}
        empty={t('res.none')}
        rows={visible.map((r) => ({
          key: r._id,
          className: r.status !== 'booked' ? 'faded' : '',
          cells: [
            <>
              <strong>{r.time}</strong> <span className="muted">{t('res.minutes', { n: r.duration_min })}</span>
            </>,
            <>
              {nameOf(clients, r.client_id) || t('walkIn')}
              {r.notes && <div className="muted">{r.notes}</div>}
            </>,
            nameOf(stylists, r.stylist_id),
            r.service_ids.map((id) => nameOf(services, id)).filter(Boolean).join(', '),
            <span className={'badge ' + r.status}>{t('status.' + r.status)}</span>,
            {
              className: 'actions',
              content: r.status === 'booked' && (
                <>
                  <BA_BUTTON
                    size="small"
                    onClick={() => onCheckout({ reservation_id: r._id, client_id: r.client_id, stylist_id: r.stylist_id, service_ids: r.service_ids })}
                  >
                    {t('res.checkout')}
                  </BA_BUTTON>
                  <BA_BUTTON variant="ghost" size="small" onClick={() => open(r)}>
                    {t('edit')}
                  </BA_BUTTON>
                  <BA_BUTTON variant="ghost" size="small" onClick={() => setStatus(r, 'no_show')}>
                    {t('res.noShow')}
                  </BA_BUTTON>
                  <BA_BUTTON variant="danger" size="small" onClick={() => setStatus(r, 'cancelled')}>
                    {t('res.cancel')}
                  </BA_BUTTON>
                </>
              ),
            },
          ],
        }))}
      />

      {form && (
        <BA_MODAL title={form._id ? t('res.editTitle') : t('res.newTitle')} onClose={() => setForm(null)}>
          <form className="form" onSubmit={save}>
            <div className="row">
              <BA_INPUT type="date" label={t('date')} required value={form.date} onChange={(e) => patch({ date: e.target.value })} />
              <BA_INPUT type="time" label={t('res.time')} required value={form.time} onChange={(e) => patch({ time: e.target.value })} />
            </div>
            <BA_SELECT
              label={t('stylist')}
              required
              value={form.stylist_id}
              onChange={(e) => patch({ stylist_id: e.target.value })}
              options={activeStylists.map((s) => ({ value: s._id, label: s.name }))}
            />
            {!form.newClient ? (
              <div className="row">
                <BA_SEARCH_SELECT
                  label={t('client')}
                  value={form.client_id}
                  onChange={(client_id) => patch({ client_id })}
                  placeholder={t('res.walkInNoRecord')}
                  options={clientOptions}
                />
                <BA_BUTTON variant="ghost" size="small" onClick={() => patch({ newClient: true })}>
                  {t('res.newClient')}
                </BA_BUTTON>
              </div>
            ) : (
              <div className="row">
                <BA_INPUT label={t('res.newClientName')} required value={form.client_name} onChange={(e) => patch({ client_name: e.target.value })} />
                <BA_INPUT label={t('phone')} value={form.client_phone} onChange={(e) => patch({ client_phone: e.target.value })} />
                <BA_BUTTON variant="ghost" size="small" onClick={() => patch({ newClient: false })}>
                  {t('res.pickExisting')}
                </BA_BUTTON>
              </div>
            )}
            <div>
              <span className="label">{t('tab.services')}</span>
              <BA_CHIPS
                options={activeServices.map((s) => ({ value: s._id, label: s.name }))}
                value={form.service_ids}
                onToggle={toggleService}
                empty={t('res.noServices')}
              />
            </div>
            <BA_INPUT label={t('notes')} value={form.notes} onChange={(e) => patch({ notes: e.target.value })} />
            <BA_FORM_ACTIONS onCancel={() => setForm(null)} cancelLabel={t('close')} />
          </form>
        </BA_MODAL>
      )}
    </section>
  )
}
