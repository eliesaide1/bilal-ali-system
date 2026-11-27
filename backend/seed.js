// Fills the database with sample data so the system can be tried out:
// stylists, services, products, clients, today's reservations and two weeks of sales.
//
//   npm run seed            adds the sample data (refuses if business data already exists)
//   npm run seed -- --force adds it anyway, next to what is already there
//
// It never touches user accounts.
import { MongoClient } from 'mongodb'

try {
  process.loadEnvFile()
} catch {
  // no .env file; rely on real environment variables
}

const pad = (n) => String(n).padStart(2, '0')
const dateStr = (d) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
const daysAgo = (n) => {
  const d = new Date()
  d.setDate(d.getDate() - n)
  return dateStr(d)
}

// Small repeatable random generator, so every run produces the same sample.
let state = 42
const random = () => {
  state = (state * 1664525 + 1013904223) % 4294967296
  return state / 4294967296
}
const pick = (list) => list[Math.floor(random() * list.length)]

const client = await new MongoClient(process.env.MONGODB_URI, { serverSelectionTimeoutMS: 5000 }).connect()
const db = client.db(process.env.DB_NAME || 'salon')

try {
  const existing = {}
  for (const name of ['stylists', 'services', 'products', 'clients', 'reservations', 'sales']) existing[name] = await db.collection(name).countDocuments()
  const total = Object.values(existing).reduce((a, b) => a + b, 0)
  if (total > 0 && !process.argv.includes('--force')) {
    console.log('The database already has data, so nothing was added:', existing)
    console.log('Run "npm run seed -- --force" to add the sample data next to it.')
    process.exit(1)
  }

  // Money is stored in cents.
  const stylists = [
    { name: 'Ali', phone: '70 111 222', commission_pct: 40, active: true },
    { name: 'Hassan', phone: '71 333 444', commission_pct: 35, active: true },
    { name: 'Omar', phone: '76 555 666', commission_pct: 35, active: true },
  ]
  const services = [
    { name: 'Haircut', price: 1000, duration_min: 30, active: true },
    { name: 'Beard trim', price: 500, duration_min: 15, active: true },
    { name: 'Haircut + beard', price: 1300, duration_min: 45, active: true },
    { name: 'Kids haircut', price: 700, duration_min: 20, active: true },
    { name: 'Hot towel shave', price: 800, duration_min: 20, active: true },
    { name: 'Hair wash', price: 300, duration_min: 10, active: true },
    { name: 'Hair color', price: 2000, duration_min: 45, active: true },
    { name: 'Facial', price: 1500, duration_min: 30, active: true },
  ]
  const products = [
    { name: 'Hair wax', price: 1200, cost: 600, stock: 18, low_stock_at: 5, active: true },
    { name: 'Beard oil', price: 1500, cost: 800, stock: 9, low_stock_at: 4, active: true },
    { name: 'Shampoo', price: 1000, cost: 550, stock: 14, low_stock_at: 5, active: true },
    { name: 'Hair spray', price: 900, cost: 450, stock: 3, low_stock_at: 4, active: true },
    { name: 'Aftershave', price: 1400, cost: 700, stock: 7, low_stock_at: 3, active: true },
    { name: 'Comb', price: 300, cost: 100, stock: 25, low_stock_at: 8, active: true },
  ]
  const clients = [
    { name: 'Sami Haddad', phone: '03 100 201', notes: 'Fade, number 2 on the sides' },
    { name: 'Karim Nassar', phone: '70 100 202', notes: '' },
    { name: 'Rami Khoury', phone: '71 100 203', notes: 'Sensitive skin, no aftershave' },
    { name: 'Fadi Saad', phone: '76 100 204', notes: '' },
    { name: 'Jad Mansour', phone: '78 100 205', notes: 'Prefers Ali' },
    { name: 'Tarek Aoun', phone: '03 100 206', notes: '' },
    { name: 'Nabil Farah', phone: '70 100 207', notes: 'Comes with his son' },
    { name: 'Ziad Karam', phone: '71 100 208', notes: '' },
    { name: 'Marwan Issa', phone: '76 100 209', notes: '' },
    { name: 'Elias Tannous', phone: '81 100 210', notes: 'Beard only' },
  ]
  for (const [name, docs] of Object.entries({ stylists, services, products, clients })) await db.collection(name).insertMany(docs)

  // Two weeks of past sales, so the reports have something to show.
  const counter = await db.collection('counters').findOne({ _id: 'sale' })
  let number = counter?.seq || 0
  const sales = []
  for (let day = 14; day >= 1; day--) {
    const date = daysAgo(day)
    const count = 4 + Math.floor(random() * 5)
    for (let i = 0; i < count; i++) {
      const stylist = pick(stylists)
      const customer = random() < 0.7 ? pick(clients) : null
      const items = [{ kind: 'service', qty: 1, source: pick(services) }]
      if (random() < 0.35) items.push({ kind: 'service', qty: 1, source: pick(services.filter((s) => s !== items[0].source)) })
      if (random() < 0.3) items.push({ kind: 'product', qty: 1, source: pick(products) })
      const lines = items.map((it) => ({ kind: it.kind, ref_id: it.source._id, name: it.source.name, unit_price: it.source.price, qty: it.qty }))
      const subtotal = lines.reduce((sum, l) => sum + l.unit_price * l.qty, 0)
      const discount = random() < 0.15 ? 200 : 0
      const time = `${pad(9 + Math.floor(random() * 10))}:${pick(['00', '15', '30', '45'])}`
      sales.push({
        number: ++number,
        created_at: `${date} ${time}`,
        date,
        client_id: customer?._id || null,
        client_name: customer?.name || 'Walk-in',
        stylist_id: stylist._id,
        stylist_name: stylist.name,
        reservation_id: null,
        items: lines,
        subtotal,
        discount,
        total: subtotal - discount,
        payment_method: random() < 0.75 ? 'cash' : 'card',
        cashier: 'Sample data',
      })
    }
  }
  sales.sort((a, b) => a.created_at.localeCompare(b.created_at)).forEach((s, i) => (s.number = (counter?.seq || 0) + i + 1))
  await db.collection('sales').insertMany(sales)
  await db.collection('counters').updateOne({ _id: 'sale' }, { $set: { seq: number } }, { upsert: true })

  // Reservations for today and tomorrow. Each stylist's bookings do not overlap.
  const reservations = []
  const book = (date, time, stylist, customer, serviceList, notes = '') =>
    reservations.push({
      date,
      time,
      duration_min: serviceList.reduce((sum, s) => sum + s.duration_min, 0),
      stylist_id: stylist._id,
      client_id: customer?._id || null,
      service_ids: serviceList.map((s) => s._id),
      notes,
      status: 'booked',
      sale_id: null,
    })
  const [ali, hassan, omar] = stylists
  const [haircut, beard, combo, kids, shave, , color] = services
  const today = daysAgo(0)
  const tomorrow = daysAgo(-1)
  book(today, '10:00', ali, clients[0], [combo])
  book(today, '11:00', ali, clients[4], [haircut])
  book(today, '14:30', ali, clients[2], [haircut, beard])
  book(today, '10:30', hassan, clients[6], [haircut, kids], 'Father and son')
  book(today, '12:00', hassan, null, [shave])
  book(today, '16:00', hassan, clients[9], [beard])
  book(today, '11:30', omar, clients[1], [color])
  book(today, '15:00', omar, clients[7], [haircut])
  book(tomorrow, '10:00', ali, clients[5], [haircut])
  book(tomorrow, '11:00', hassan, clients[3], [combo])
  book(tomorrow, '13:00', omar, clients[8], [haircut, beard])
  await db.collection('reservations').insertMany(reservations)

  console.log(
    `Added ${stylists.length} stylists, ${services.length} services, ${products.length} products, ${clients.length} clients, ` +
      `${reservations.length} reservations and ${sales.length} sales to the "${db.databaseName}" database.`,
  )
} finally {
  await client.close()
}
