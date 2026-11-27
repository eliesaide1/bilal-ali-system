// Every backend endpoint the app calls is listed in this file, and every call
// goes through the single ClientProxy function below.
import { showAlert } from '../components/BA_ALERT'
import { getLang, t } from './i18n'
import type { AuthStatus, Client, CrudService, NewSale, Product, Report, Reservation, Sale, Service, Stylist, User } from './types'

type Method = 'GET' | 'POST' | 'PUT'

/**
 * The one place that talks to the backend.
 * Any backend error is shown to the user by the BA_ALERT component, and the
 * returned promise rejects so the caller stops what it was doing.
 */
export async function ClientProxy<T>(method: Method, endpoint: string, body?: unknown): Promise<T> {
  let response: Response
  try {
    response = await fetch('/api' + endpoint, {
      method,
      credentials: 'same-origin',
      // X-Lang tells the backend which language to write error messages in.
      headers: { 'X-Lang': getLang(), ...(body ? { 'Content-Type': 'application/json' } : {}) },
      body: body ? JSON.stringify(body) : undefined,
    })
  } catch {
    const message = t('networkError')
    showAlert(message)
    throw new Error(message)
  }
  const data = await response.json().catch(() => null)
  if (!response.ok) {
    const message = data?.error || t('requestFailed', { status: response.status })
    showAlert(message)
    throw new Error(message)
  }
  return data as T
}

// ---------- endpoints ----------

export const AuthService = {
  status: () => ClientProxy<AuthStatus>('GET', '/status'),
  setup: (body: { name: string; username: string; password: string }) => ClientProxy<User>('POST', '/setup', body),
  login: (body: { username: string; password: string }) => ClientProxy<User>('POST', '/login', body),
  logout: () => ClientProxy<{ ok: true }>('POST', '/logout'),
}

export const StylistService: CrudService<Stylist> = {
  list: () => ClientProxy('GET', '/stylists'),
  create: (body) => ClientProxy('POST', '/stylists', body),
  update: (id, body) => ClientProxy('PUT', `/stylists/${id}`, body),
}

export const ServiceService: CrudService<Service> = {
  list: () => ClientProxy('GET', '/services'),
  create: (body) => ClientProxy('POST', '/services', body),
  update: (id, body) => ClientProxy('PUT', `/services/${id}`, body),
}

export const ProductService: CrudService<Product> = {
  list: () => ClientProxy('GET', '/products'),
  create: (body) => ClientProxy('POST', '/products', body),
  update: (id, body) => ClientProxy('PUT', `/products/${id}`, body),
}

export const ClientService: CrudService<Client> = {
  list: () => ClientProxy('GET', '/clients'),
  create: (body) => ClientProxy('POST', '/clients', body),
  update: (id, body) => ClientProxy('PUT', `/clients/${id}`, body),
}

export const ReservationService = {
  listByDate: (date: string) => ClientProxy<Reservation[]>('GET', `/reservations?date=${date}`),
  create: (body: object) => ClientProxy<Reservation>('POST', '/reservations', body),
  update: (id: string, body: object) => ClientProxy<Reservation>('PUT', `/reservations/${id}`, body),
  setStatus: (id: string, status: 'cancelled' | 'no_show') => ClientProxy<{ ok: true }>('POST', `/reservations/${id}/status`, { status }),
}

export const SaleService = {
  create: (body: NewSale) => ClientProxy<Sale>('POST', '/sales', body),
}

export const ReportService = {
  get: (from: string, to: string) => ClientProxy<Report>('GET', `/reports?from=${from}&to=${to}`),
}

export const UserService = {
  list: () => ClientProxy<User[]>('GET', '/users'),
  create: (body: object) => ClientProxy<User>('POST', '/users', body),
  update: (id: string, body: object) => ClientProxy<{ ok: true }>('PUT', `/users/${id}`, body),
}
