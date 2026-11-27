import express from 'express'
import { ObjectId } from 'mongodb'
import { dbMiddleware } from './db.js'
import { hashPassword, verifyPassword, signToken, verifyToken } from './auth.js'
import { translateError } from './i18n.js'

class HttpError extends Error {
  constructor(status, message) {
    super(message)
    this.status = status
  }
}
const fail = (status, message) => {
  throw new HttpError(status, message)
}

// ---------- validation helpers ----------
const DATE_RE = /^\d{4}-\d{2}-\d{2}$/
const TIME_RE = /^([01]\d|2[0-3]):[0-5]\d$/
const DATETIME_RE = /^\d{4}-\d{2}-\d{2} ([01]\d|2[0-3]):[0-5]\d$/

function str(v, name, max = 120, required = false) {
  const s = v == null ? '' : String(v).trim()
  if (required && !s) fail(400, `${name} is required`)
  if (s.length > max) fail(400, `${name} is too long`)
  return s
}
function int(v, name, max = 1e9) {
  const n = Number(v)
  if (!Number.isInteger(n) || n < 0 || n > max) fail(400, `${name} must be a whole number between 0 and ${max}`)
  return n
}
function oid(v, name) {
  if (typeof v !== 'string' || !/^[0-9a-f]{24}$/i.test(v)) fail(400, `Invalid ${name}`)
  return new ObjectId(v)
}
const optOid = (v, name) => (v == null || v === '' ? null : oid(v, name))
function pattern(v, re, name) {
  if (typeof v !== 'string' || !re.test(v)) fail(400, `Invalid ${name}`)
  return v
}
const toMin = (t) => Number(t.slice(0, 2)) * 60 + Number(t.slice(3, 5))

// ---------- sessions ----------
const COOKIE = 'salon_session'
const SESSION_SECONDS = 30 * 24 * 3600

function readCookie(req, name) {
  for (const part of (req.headers.cookie || '').split(';')) {
    const i = part.indexOf('=')
    if (i > 0 && part.slice(0, i).trim() === name) return part.slice(i + 1).trim()
  }
  return null
}
function cookieAttrs(req) {
  const local = /^(localhost|127\.0\.0\.1)(:|$)/.test(req.headers.host || '')
  return `HttpOnly; Path=/; SameSite=Lax${local ? '' : '; Secure'}`
}
function setSession(req, res, user) {
  // "pw" ties the session to the current password, so a reset logs old sessions out.
  const token = signToken({ uid: String(user._id), pw: user.password.slice(-8), exp: Date.now() + SESSION_SECONDS * 1000 })
  res.setHeader('Set-Cookie', `${COOKIE}=${token}; Max-Age=${SESSION_SECONDS}; ${cookieAttrs(req)}`)
}
const publicUser = (u) => ({ _id: u._id, name: u.name, username: u.username, role: u.role, active: u.active })

async function currentUser(req) {
  const payload = verifyToken(readCookie(req, COOKIE))
  if (!payload || !ObjectId.isValid(payload.uid)) return null
  const db = await req.db()
  const user = await db.collection('users').findOne({ _id: new ObjectId(payload.uid), active: true })
  if (!user || user.password.slice(-8) !== payload.pw) return null
  return publicUser(user)
}

function parseUserFields(b, { passwordRequired }) {
  const out = {
    name: str(b.name, 'Name', 80, true),
    username: str(b.username, 'Username', 40, true).toLowerCase(),
  }
  if (!/^[a-z0-9._-]{3,40}$/.test(out.username)) fail(400, 'Username must be 3+ letters, numbers, dots or dashes')
  const password = b.password == null ? '' : String(b.password)
  if (password || passwordRequired) {
    if (password.length < 8 || password.length > 200) fail(400, 'Password must be at least 8 characters')
    out.password = password
  }
  return out
}

// ---------- simple resources ----------
const NAME = { t: 'str', req: true }
const MONEY = { t: 'int' }
const ACTIVE = { t: 'bool' }
const RESOURCES = {
  stylists: { ownerWrite: true, fields: { name: NAME, phone: { t: 'str', max: 40 }, commission_pct: { t: 'int', max: 100 }, active: ACTIVE } },
  services: { ownerWrite: true, fields: { name: NAME, price: MONEY, duration_min: { t: 'int', max: 600 }, active: ACTIVE } },
  products: {
    ownerWrite: true,
    fields: { name: NAME, price: MONEY, cost: MONEY, stock: { t: 'int', max: 1e6 }, low_stock_at: { t: 'int', max: 1e6 }, active: ACTIVE },
  },
  clients: { ownerWrite: false, fields: { name: NAME, phone: { t: 'str', max: 40 }, notes: { t: 'str', max: 1000 } } },
}

function parseFields(fields, body) {
  const out = {}
  for (const [key, f] of Object.entries(fields)) {
    const v = body?.[key]
    if (f.t === 'str') out[key] = str(v, key, f.max || 120, f.req)
    else if (f.t === 'int') out[key] = int(v ?? 0, key, f.max ?? 1e9)
    else out[key] = v !== false
  }
  return out
}

const ownerOnly = (req, res, next) => (req.user.role === 'owner' ? next() : next(new HttpError(403, 'Only the owner can do this')))

export function createApp() {
  const app = express()
  app.disable('x-powered-by')
  app.use(express.json({ limit: '100kb' }))
  app.use('/api', dbMiddleware)

  const api = express.Router()

  // ---------- auth ----------
  api.get('/status', async (req, res) => {
    const db = await req.db()
    const user = await currentUser(req)
    const needsSetup = !user && (await db.collection('users').countDocuments({}, { limit: 1 })) === 0
    res.json({ needsSetup, user })
  })

  api.post('/setup', async (req, res) => {
    const db = await req.db()
    const users = db.collection('users')
    if ((await users.countDocuments({}, { limit: 1 })) > 0) fail(403, 'Setup is already done')
    const f = parseUserFields(req.body || {}, { passwordRequired: true })
    await users.createIndex({ username: 1 }, { unique: true })
    const doc = { name: f.name, username: f.username, password: await hashPassword(f.password), role: 'owner', active: true }
    const { insertedId } = await users.insertOne(doc)
    setSession(req, res, { ...doc, _id: insertedId })
    res.json(publicUser({ ...doc, _id: insertedId }))
  })

  api.post('/login', async (req, res) => {
    const db = await req.db()
    const users = db.collection('users')
    const username = str(req.body?.username, 'Username', 40, true).toLowerCase()
    const password = String(req.body?.password ?? '')
    const user = await users.findOne({ username, active: true })
    if (user?.lock_until > Date.now()) fail(429, 'Too many wrong attempts. Try again in 15 minutes.')
    if (!user || !(await verifyPassword(password, user.password))) {
      if (user) {
        const locked = (user.failed || 0) + 1 >= 5
        await users.updateOne({ _id: user._id }, locked ? { $set: { failed: 0, lock_until: Date.now() + 15 * 60000 } } : { $inc: { failed: 1 } })
      }
      fail(401, 'Wrong username or password')
    }
    if (user.failed || user.lock_until) await users.updateOne({ _id: user._id }, { $set: { failed: 0, lock_until: 0 } })
    setSession(req, res, user)
    res.json(publicUser(user))
  })

  api.post('/logout', (req, res) => {
    res.setHeader('Set-Cookie', `${COOKIE}=; Max-Age=0; ${cookieAttrs(req)}`)
    res.json({ ok: true })
  })

  // Everything below requires a logged-in user.
  api.use(async (req, res, next) => {
    req.user = await currentUser(req)
    if (!req.user) fail(401, 'Please log in')
    next()
  })

  // ---------- stylists / services / products / clients ----------
  for (const [name, cfg] of Object.entries(RESOURCES)) {
    const guard = cfg.ownerWrite ? ownerOnly : (req, res, next) => next()

    api.get(`/${name}`, async (req, res) => {
      const db = await req.db()
      const rows = await db.collection(name).find().sort({ name: 1 }).toArray()
      // Staff never receive product costs or stylist commission rates.
      if (req.user.role !== 'owner') {
        for (const r of rows) {
          if (name === 'products') delete r.cost
          if (name === 'stylists') delete r.commission_pct
        }
      }
      res.json(rows)
    })

    api.post(`/${name}`, guard, async (req, res) => {
      const db = await req.db()
      const doc = parseFields(cfg.fields, req.body)
      const { insertedId } = await db.collection(name).insertOne(doc)
      res.json({ ...doc, _id: insertedId })
    })

    api.put(`/${name}/:id`, guard, async (req, res) => {
      const db = await req.db()
      const _id = oid(req.params.id, 'id')
      const doc = parseFields(cfg.fields, req.body)
      const r = await db.collection(name).updateOne({ _id }, { $set: doc })
      if (!r.matchedCount) fail(404, 'Not found')
      res.json({ ...doc, _id })
    })
  }

  // ---------- reservations ----------
  async function parseReservation(req, db, selfId) {
    const b = req.body || {}
    const date = pattern(b.date, DATE_RE, 'date')
    const time = pattern(b.time, TIME_RE, 'time')
    const stylist_id = oid(b.stylist_id, 'stylist')
    const client_id = optOid(b.client_id, 'client')
    const rawServices = Array.isArray(b.service_ids) ? b.service_ids : []
    if (rawServices.length > 20) fail(400, 'Too many services')
    const service_ids = [...new Set(rawServices.map(String))].map((s) => oid(s, 'service'))
    const notes = str(b.notes, 'Notes', 500)

    if (!(await db.collection('stylists').findOne({ _id: stylist_id, active: true }))) fail(400, 'Stylist not found')
    if (client_id && !(await db.collection('clients').findOne({ _id: client_id }))) fail(400, 'Client not found')

    let duration_min = 0
    if (service_ids.length) {
      const services = await db.collection('services').find({ _id: { $in: service_ids } }).toArray()
      if (services.length !== service_ids.length) fail(400, 'Service not found')
      duration_min = services.reduce((sum, s) => sum + (s.duration_min || 0), 0)
    }
    if (!duration_min) duration_min = 30

    const start = toMin(time)
    const end = start + duration_min
    const filter = { stylist_id, date, status: { $in: ['booked', 'done'] } }
    if (selfId) filter._id = { $ne: selfId }
    for (const other of await db.collection('reservations').find(filter).toArray()) {
      const s = toMin(other.time)
      if (start < s + other.duration_min && s < end) fail(409, `This stylist already has a reservation at ${other.time}`)
    }
    return { date, time, duration_min, stylist_id, client_id, service_ids, notes }
  }

  api.get('/reservations', async (req, res) => {
    const db = await req.db()
    const date = pattern(req.query.date, DATE_RE, 'date')
    res.json(await db.collection('reservations').find({ date }).sort({ time: 1 }).toArray())
  })

  api.post('/reservations', async (req, res) => {
    const db = await req.db()
    const doc = { ...(await parseReservation(req, db, null)), status: 'booked', sale_id: null }
    const { insertedId } = await db.collection('reservations').insertOne(doc)
    res.json({ ...doc, _id: insertedId })
  })

  api.put('/reservations/:id', async (req, res) => {
    const db = await req.db()
    const _id = oid(req.params.id, 'id')
    const existing = await db.collection('reservations').findOne({ _id })
    if (!existing) fail(404, 'Reservation not found')
    if (existing.status !== 'booked') fail(409, 'Only booked reservations can be edited')
    const doc = await parseReservation(req, db, _id)
    await db.collection('reservations').updateOne({ _id }, { $set: doc })
    res.json({ ...existing, ...doc })
  })

  api.post('/reservations/:id/status', async (req, res) => {
    const db = await req.db()
    const _id = oid(req.params.id, 'id')
    const status = req.body?.status
    if (status !== 'cancelled' && status !== 'no_show') fail(400, 'Invalid status')
    const r = await db.collection('reservations').updateOne({ _id, status: 'booked' }, { $set: { status } })
    if (!r.matchedCount) fail(409, 'Only booked reservations can be changed')
    res.json({ ok: true })
  })

  // ---------- sales (checkout) ----------
  api.post('/sales', async (req, res) => {
    const db = await req.db()
    const b = req.body || {}
    const raw = Array.isArray(b.items) ? b.items : []
    if (!raw.length || raw.length > 50) fail(400, 'Add at least one service or product')

    const wanted = new Map()
    for (const it of raw) {
      if (it?.kind !== 'service' && it?.kind !== 'product') fail(400, 'Invalid item')
      const id = oid(it.id, 'item')
      const qty = int(it.qty ?? 1, 'Quantity', 1000)
      if (qty < 1) fail(400, 'Quantity must be at least 1')
      const key = `${it.kind}:${id}`
      wanted.set(key, { kind: it.kind, id, qty: (wanted.get(key)?.qty || 0) + qty })
    }
    const list = [...wanted.values()]
    const idsOf = (kind) => list.filter((x) => x.kind === kind).map((x) => x.id)
    const load = async (coll, ids) =>
      new Map((ids.length ? await db.collection(coll).find({ _id: { $in: ids } }).toArray() : []).map((d) => [String(d._id), d]))
    const [services, products] = await Promise.all([load('services', idsOf('service')), load('products', idsOf('product'))])

    // Prices always come from the database, never from the browser.
    const items = list.map((x) => {
      const d = (x.kind === 'service' ? services : products).get(String(x.id))
      if (!d) fail(400, 'An item in the bill no longer exists')
      return { kind: x.kind, ref_id: d._id, name: d.name, unit_price: d.price, qty: x.qty }
    })

    const stylist_id = optOid(b.stylist_id, 'stylist')
    const client_id = optOid(b.client_id, 'client')
    const reservation_id = optOid(b.reservation_id, 'reservation')
    if (!stylist_id && items.some((i) => i.kind === 'service')) fail(400, 'Choose the stylist who did the service')
    const stylist = stylist_id && (await db.collection('stylists').findOne({ _id: stylist_id }))
    if (stylist_id && !stylist) fail(400, 'Stylist not found')
    const client = client_id && (await db.collection('clients').findOne({ _id: client_id }))
    if (client_id && !client) fail(400, 'Client not found')
    if (reservation_id && !(await db.collection('reservations').findOne({ _id: reservation_id, status: 'booked' })))
      fail(409, 'This reservation was already closed')

    const payment_method = ['cash', 'card', 'other'].includes(b.payment_method) ? b.payment_method : fail(400, 'Choose a payment method')
    const created_at = pattern(b.created_at, DATETIME_RE, 'time')
    const subtotal = items.reduce((sum, i) => sum + i.unit_price * i.qty, 0)
    const discount = int(b.discount ?? 0, 'Discount')
    if (discount > subtotal) fail(400, 'Discount cannot be more than the total')

    const productsColl = db.collection('products')
    const taken = []
    let sale
    try {
      for (const it of items.filter((i) => i.kind === 'product')) {
        const r = await productsColl.updateOne({ _id: it.ref_id, stock: { $gte: it.qty } }, { $inc: { stock: -it.qty } })
        if (!r.modifiedCount) fail(409, `Not enough "${it.name}" in stock`)
        taken.push(it)
      }
      const counter = await db
        .collection('counters')
        .findOneAndUpdate({ _id: 'sale' }, { $inc: { seq: 1 } }, { upsert: true, returnDocument: 'after' })
      sale = {
        number: counter.seq,
        created_at,
        date: created_at.slice(0, 10),
        client_id,
        client_name: client?.name || 'Walk-in',
        stylist_id,
        stylist_name: stylist?.name || '',
        reservation_id,
        items,
        subtotal,
        discount,
        total: subtotal - discount,
        payment_method,
        cashier: req.user.name,
      }
      const { insertedId } = await db.collection('sales').insertOne(sale)
      sale._id = insertedId
    } catch (err) {
      // Put stock back if the sale could not be saved.
      for (const it of taken) await productsColl.updateOne({ _id: it.ref_id }, { $inc: { stock: it.qty } }).catch(() => {})
      throw err
    }
    if (reservation_id) await db.collection('reservations').updateOne({ _id: reservation_id }, { $set: { status: 'done', sale_id: sale._id } })
    res.json(sale)
  })

  // ---------- reports (owner) ----------
  api.get('/reports', ownerOnly, async (req, res) => {
    const db = await req.db()
    const from = pattern(req.query.from, DATE_RE, 'from date')
    const to = pattern(req.query.to, DATE_RE, 'to date')
    const [sales, stylists, lowStock] = await Promise.all([
      db.collection('sales').find({ date: { $gte: from, $lte: to } }).sort({ created_at: -1 }).toArray(),
      db.collection('stylists').find().toArray(),
      db.collection('products').find({ active: true, $expr: { $lte: ['$stock', '$low_stock_at'] } }).sort({ name: 1 }).toArray(),
    ])
    const pct = new Map(stylists.map((s) => [String(s._id), s.commission_pct || 0]))
    const totals = { sales: sales.length, revenue: 0, discounts: 0, services: 0, products: 0 }
    const byMethod = {}
    const byStylist = new Map()
    const byItem = new Map()
    const byDay = new Map()
    for (const s of sales) {
      totals.revenue += s.total
      totals.discounts += s.discount
      byMethod[s.payment_method] = (byMethod[s.payment_method] || 0) + s.total
      byDay.set(s.date, (byDay.get(s.date) || 0) + s.total)
      const key = s.stylist_id ? String(s.stylist_id) : ''
      const st = byStylist.get(key) || { name: s.stylist_name || 'No stylist', clients: 0, services: 0, products: 0, commission_pct: pct.get(key) || 0 }
      st.clients += 1
      for (const i of s.items) {
        const amount = i.unit_price * i.qty
        totals[i.kind === 'service' ? 'services' : 'products'] += amount
        st[i.kind === 'service' ? 'services' : 'products'] += amount
        const item = byItem.get(`${i.kind}:${i.name}`) || { kind: i.kind, name: i.name, qty: 0, revenue: 0 }
        item.qty += i.qty
        item.revenue += amount
        byItem.set(`${i.kind}:${i.name}`, item)
      }
      byStylist.set(key, st)
    }
    res.json({
      totals,
      byMethod,
      byStylist: [...byStylist.values()].map((s) => ({ ...s, commission: Math.round((s.services * s.commission_pct) / 100) })),
      byItem: [...byItem.values()].sort((a, b) => b.revenue - a.revenue),
      byDay: [...byDay.entries()].sort().map(([date, revenue]) => ({ date, revenue })),
      lowStock,
      sales: sales.slice(0, 200),
    })
  })

  // ---------- users (owner) ----------
  api.get('/users', ownerOnly, async (req, res) => {
    const db = await req.db()
    res.json((await db.collection('users').find().sort({ name: 1 }).toArray()).map(publicUser))
  })

  api.post('/users', ownerOnly, async (req, res) => {
    const db = await req.db()
    const f = parseUserFields(req.body || {}, { passwordRequired: true })
    const role = req.body?.role === 'owner' ? 'owner' : 'staff'
    const doc = { name: f.name, username: f.username, password: await hashPassword(f.password), role, active: true }
    try {
      const { insertedId } = await db.collection('users').insertOne(doc)
      res.json(publicUser({ ...doc, _id: insertedId }))
    } catch (err) {
      if (err?.code === 11000) fail(409, 'That username is already taken')
      throw err
    }
  })

  api.put('/users/:id', ownerOnly, async (req, res) => {
    const db = await req.db()
    const _id = oid(req.params.id, 'id')
    const f = parseUserFields(req.body || {}, { passwordRequired: false })
    const role = req.body?.role === 'owner' ? 'owner' : 'staff'
    const active = req.body?.active !== false
    if (_id.equals(req.user._id) && (!active || role !== 'owner')) fail(400, 'You cannot disable or demote your own account')
    const set = { name: f.name, username: f.username, role, active }
    if (f.password) set.password = await hashPassword(f.password)
    try {
      const r = await db.collection('users').updateOne({ _id }, { $set: set })
      if (!r.matchedCount) fail(404, 'User not found')
    } catch (err) {
      if (err?.code === 11000) fail(409, 'That username is already taken')
      throw err
    }
    // Keep the owner logged in after changing their own password.
    if (f.password && _id.equals(req.user._id)) setSession(req, res, { _id, password: set.password })
    res.json({ ok: true })
  })

  app.use('/api', api)
  app.use('/api', (req, res) => res.status(404).json({ error: translateError('Not found', req.headers['x-lang']) }))
  app.use((err, req, res, next) => {
    const status = err.status >= 400 && err.status < 500 ? err.status : 500
    if (status === 500) console.error(err)
    const message = status === 500 ? 'Something went wrong on the server' : err.message
    res.status(status).json({ error: translateError(message, req.headers['x-lang']) })
  })
  return app
}
