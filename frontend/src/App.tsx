import { useEffect, useState } from 'react'
import { AuthService } from './shared/sharedservice'
import { SALON_NAME } from './shared/config'
import { t, useLang } from './shared/i18n'
import type { AuthStatus, CheckoutPrefill, User } from './shared/types'
import BA_ALERT from './components/BA_ALERT'
import BA_BUTTON from './components/BA_BUTTON'
import BA_LANG_SWITCH from './components/BA_LANG_SWITCH'
import AuthScreen from './screens/AuthScreen'
import ReservationsScreen from './screens/ReservationsScreen'
import CheckoutScreen from './screens/CheckoutScreen'
import StylistsScreen from './screens/StylistsScreen'
import ClientsScreen from './screens/ClientsScreen'
import ServicesScreen from './screens/ServicesScreen'
import ProductsScreen from './screens/ProductsScreen'
import ReportsScreen from './screens/ReportsScreen'
import UsersScreen from './screens/UsersScreen'

type Tab = 'reservations' | 'checkout' | 'stylists' | 'clients' | 'services' | 'products' | 'reports' | 'users'

const TABS: { key: Tab; ownerOnly?: boolean }[] = [
  { key: 'reservations' },
  { key: 'checkout' },
  { key: 'stylists' },
  { key: 'clients' },
  { key: 'services' },
  { key: 'products' },
  { key: 'reports', ownerOnly: true },
  { key: 'users', ownerOnly: true },
]

export default function App() {
  const [status, setStatus] = useState<AuthStatus | null>(null)
  // Changing the language remounts the screens below (key={lang}) so every text is redrawn.
  const lang = useLang()

  const load = () => AuthService.status().then(setStatus).catch(() => {})
  useEffect(() => {
    load()
  }, [])

  return (
    <>
      <BA_ALERT />
      {!status ? (
        <div className="auth muted">{t('loading')}</div>
      ) : !status.user ? (
        <AuthScreen key={lang} setup={status.needsSetup} onDone={load} />
      ) : (
        <Shell key={lang} user={status.user} onLogout={() => AuthService.logout().then(load).catch(() => {})} />
      )}
    </>
  )
}

function Shell({ user, onLogout }: { user: User; onLogout: () => void }) {
  const [tab, setTab] = useState<Tab>('reservations')
  const [prefill, setPrefill] = useState<CheckoutPrefill | null>(null)
  const isOwner = user.role === 'owner'

  const go = (next: Tab) => {
    if (next !== 'checkout') setPrefill(null)
    setTab(next)
  }

  return (
    <div className="app">
      <header>
        <strong className="brand">{SALON_NAME}</strong>
        <nav>
          {TABS.filter((item) => isOwner || !item.ownerOnly).map((item) => (
            <BA_BUTTON key={item.key} className={tab === item.key ? 'tab on' : 'tab'} onClick={() => go(item.key)}>
              {t('tab.' + item.key)}
            </BA_BUTTON>
          ))}
        </nav>
        <span className="who">
          {user.name}
          <BA_LANG_SWITCH />
          <BA_BUTTON variant="ghost" size="small" onClick={onLogout}>
            {t('logout')}
          </BA_BUTTON>
        </span>
      </header>
      <main>
        {tab === 'reservations' && (
          <ReservationsScreen
            onCheckout={(p) => {
              setPrefill(p)
              setTab('checkout')
            }}
          />
        )}
        {tab === 'checkout' && <CheckoutScreen key={prefill?.reservation_id || 'new'} prefill={prefill} onDone={() => setPrefill(null)} />}
        {tab === 'stylists' && <StylistsScreen isOwner={isOwner} />}
        {tab === 'clients' && <ClientsScreen isOwner={isOwner} />}
        {tab === 'services' && <ServicesScreen isOwner={isOwner} />}
        {tab === 'products' && <ProductsScreen isOwner={isOwner} />}
        {tab === 'reports' && isOwner && <ReportsScreen />}
        {tab === 'users' && isOwner && <UsersScreen me={user} />}
      </main>
    </div>
  )
}
