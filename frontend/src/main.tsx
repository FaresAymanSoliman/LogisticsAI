import { useEffect, useState } from 'react'
import { createRoot } from 'react-dom/client'
import {
  ArrowRight, ContactRound, IdCard, LayoutDashboard, LogOut, Menu, Package, Truck, Users, X, type LucideIcon,
} from 'lucide-react'
import '@fontsource-variable/manrope'
import './style.css'
import { request, type Session } from './api'
import { Customers } from './Customers'
import { Drivers } from './Drivers'
import { Vehicles } from './Vehicles'
import { Shipments } from './Shipments'
import { Dashboard } from './Dashboard'
import { Accounts } from './Accounts'
import { TrackingPage } from './Tracking'
import { Brand, Field, Form } from './shared'

type Page = { key: string; label: string; icon: LucideIcon; content: React.ReactNode }
function pages(session: Session): Page[] {
  const items: Page[] = []
  if (session.role !== 'Driver')
    items.push({ key: 'dashboard', label: 'Overview', icon: LayoutDashboard, content: <Dashboard session={session} /> })
  items.push({ key: 'shipments', label: session.role === 'Driver' ? 'My assignment' : 'Shipments',
    icon: Package, content: <Shipments session={session} /> })
  if (session.role !== 'Driver')
    items.push({ key: 'customers', label: 'Customers', icon: ContactRound, content: <Customers session={session} /> })
  if (session.role !== 'Driver')
    items.push({ key: 'drivers', label: 'Drivers', icon: IdCard, content: <Drivers session={session} /> })
  if (session.role !== 'Driver')
    items.push({ key: 'vehicles', label: 'Vehicles', icon: Truck, content: <Vehicles session={session} /> })
  if (session.role === 'Admin')
    items.push({ key: 'accounts', label: 'Staff accounts', icon: Users, content: <Accounts session={session} /> })
  return items
}

function Workspace({ session, logout }: { session: Session; logout: () => void }) {
  const [menu, setMenu] = useState(false)
  const [hash, setHash] = useState(location.hash)
  useEffect(() => {
    const navigate = () => { setHash(location.hash); window.scrollTo(0, 0) }
    window.addEventListener('hashchange', navigate)
    return () => window.removeEventListener('hashchange', navigate)
  }, [])
  const items = pages(session)
  const active = items.find(p => p.key === hash.slice(1).split('/')[0]) ?? items[0]
  return <div className="workspace">
    <aside>
      <Brand />
      <nav id="navigation" className={menu ? 'expanded' : ''}>{items.map(({ key, label, icon: Icon }) =>
        <a key={key} onClick={() => setMenu(false)} aria-current={active?.key === key ? 'page' : undefined}
          href={'#' + key}><Icon />{label}</a>
      )}</nav>
      <div className="account"><div><b>{session.fullName}</b><small>{session.role}</small></div>
        <button className="icon menu" aria-controls="navigation" aria-label="Menu" aria-expanded={menu}
          onClick={() => setMenu(!menu)}>{menu ? <X /> : <Menu />}</button>
        <button className="icon" title="Sign out" aria-label="Sign out" onClick={logout}><LogOut /></button></div>
    </aside>
    <main key={hash}>{active?.content}</main>
  </div>
}

function App() {
  const [staff, setStaff] = useState(false)
  const [session, setSession] = useState<Session>()
  function logout() { setSession(undefined); location.hash = '' }
  useEffect(() => {
    if (!session) return
    const timeout = window.setTimeout(logout, new Date(session.expires).getTime() - Date.now())
    window.addEventListener('session-end', logout)
    return () => { window.clearTimeout(timeout); window.removeEventListener('session-end', logout) }
  }, [session])
  if (session) return <Workspace session={session} logout={logout} />
  if (!staff) return <TrackingPage signIn={() => setStaff(true)} />
  return <main className="welcome"><section className="login card">
    <Brand /><h1>Staff sign in</h1>
    <Form action={<>Sign in <ArrowRight /></>} submit={async data => setSession(await request<Session>('auth/login', undefined, data))}>
      <Field name="email" title="Work email" type="email" max={255} />
      <Field name="password" title="Password" type="password" max={128} />
    </Form>
    <button className="back" onClick={() => setStaff(false)}>Back to tracking</button>
  </section></main>
}

createRoot(document.getElementById('root')!).render(<App />)
