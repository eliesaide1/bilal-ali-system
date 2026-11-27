// Shapes of the data the backend returns. Money amounts are whole cents.

export interface Stylist {
  _id: string
  name: string
  phone: string
  commission_pct?: number // owner only
  active: boolean
}

export interface Service {
  _id: string
  name: string
  price: number
  duration_min: number
  active: boolean
}

export interface Product {
  _id: string
  name: string
  price: number
  cost?: number // owner only
  stock: number
  low_stock_at: number
  active: boolean
}

export interface Client {
  _id: string
  name: string
  phone: string
  notes: string
}

export type ReservationStatus = 'booked' | 'done' | 'cancelled' | 'no_show'

export interface Reservation {
  _id: string
  date: string // YYYY-MM-DD
  time: string // HH:MM
  duration_min: number
  stylist_id: string
  client_id: string | null
  service_ids: string[]
  notes: string
  status: ReservationStatus
  sale_id: string | null
}

export type ItemKind = 'service' | 'product'
export type PaymentMethod = 'cash' | 'card' | 'other'

export interface SaleItem {
  kind: ItemKind
  ref_id: string
  name: string
  unit_price: number
  qty: number
}

export interface Sale {
  _id: string
  number: number
  created_at: string // YYYY-MM-DD HH:MM
  date: string
  client_id: string | null
  client_name: string
  stylist_id: string | null
  stylist_name: string
  reservation_id: string | null
  items: SaleItem[]
  subtotal: number
  discount: number
  total: number
  payment_method: PaymentMethod
  cashier: string
}

export interface NewSale {
  items: { kind: ItemKind; id: string; qty: number }[]
  stylist_id: string | null
  client_id: string | null
  reservation_id: string | null
  discount: number
  payment_method: PaymentMethod
  created_at: string
}

export interface User {
  _id: string
  name: string
  username: string
  role: 'owner' | 'staff'
  active: boolean
}

export interface AuthStatus {
  needsSetup: boolean
  user: User | null
}

export interface Report {
  totals: { sales: number; revenue: number; discounts: number; services: number; products: number }
  byMethod: Partial<Record<PaymentMethod, number>>
  byStylist: { name: string; clients: number; services: number; products: number; commission_pct: number; commission: number }[]
  byItem: { kind: ItemKind; name: string; qty: number; revenue: number }[]
  byDay: { date: string; revenue: number }[]
  lowStock: Product[]
  sales: Sale[]
}

// What a reservation hands to the checkout screen.
export interface CheckoutPrefill {
  reservation_id: string
  client_id: string | null
  stylist_id: string
  service_ids: string[]
}

// The list / create / update trio that BA_CRUD works with.
export interface CrudService<T> {
  list: () => Promise<T[]>
  create: (body: object) => Promise<T>
  update: (id: string, body: object) => Promise<T>
}
