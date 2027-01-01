import { useState } from 'react'
import { ArrowRight, ChevronDown, LogIn, PackageSearch, RefreshCw } from 'lucide-react'
import { label, stamp, useData, type Status } from './api'
import { Badge, Brand, Notice, RouteLine } from './shared'
import './tracking.css'

type Tracking = {
  trackingNumber: string; status: Status; originCity: string; destinationCity: string
  estimatedDeliveryDate: string; history: { status: Status; changedAt: string }[]
}

function Parcel() {
  return <svg className="parcel" viewBox="0 0 520 420" aria-hidden="true">
    <defs>
      <pattern id="dots" width="14" height="14" patternUnits="userSpaceOnUse"><circle cx="5" cy="5" r="1.2" fill="#aec4ed" /></pattern>
      <linearGradient id="left" x2="0" y2="1"><stop stopColor="#ffae68"/><stop offset="1" stopColor="#fa7a3e"/></linearGradient>
      <linearGradient id="right" x2=".7" y2="1"><stop stopColor="#e86529"/><stop offset="1" stopColor="#bd4220"/></linearGradient>
      <filter id="blur" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="13"/></filter>
    </defs>
    <circle cx="263" cy="208" r="188" fill="url(#dots)"/>
    <ellipse cx="268" cy="341" rx="128" ry="24" filter="url(#blur)" fill="#315183" opacity=".23" />
    <path d="M52 300C-16 260 50 191 140 196S294 106 384 120S513 181 470 218" fill="none" stroke="#376acb" strokeWidth="3" strokeDasharray="6 9" strokeLinecap="round"/>
    <path d="M122 151L260 83L399 150L261 222Z" fill="#ffd39d"/>
    <path d="M122 151L261 221V357L122 285Z" fill="url(#left)"/>
    <path d="M261 221L399 150V285L261 357Z" fill="url(#right)"/>
    <path d="M176 124L207 109L346 177L314 194Z" fill="#fff0c7" />
    <path d="M314 194L346 177V229L339 227L332 236L324 235L314 245Z" fill="#f4b566"/>
    <g transform="matrix(1 .51 0 1 143 194)">
      <rect width="77" height="61" rx="3" fill="#fffaf1"/>
      <path d="M9 11H41M9 18H28M9 25H49" stroke="#26446d" strokeWidth="3"/>
      <path d="M54 10H68V24H54Z" stroke="#244064" strokeWidth="2" fill="none" />
      {[9,12,16,19,24,29,32,37,40,45,51,55,58,61,66].map((x,i) =>
        <path key={x} d={`M${x} 34v17`} stroke="#172e52" strokeWidth={i%3+1} />)}
    </g>
    <path d="M350 282V257m-7 11 7-11 7 4m13 11V247m-7 11 7-11 7 4m-36 40 38-19" stroke="#ffd69d" strokeWidth="4" fill="none" strokeLinejoin="round"/>
    <path d="M52 300C134 374 471 327 470 218" stroke="#376acb" fill="none" strokeDasharray="6 9" strokeWidth="3" strokeLinecap="round"/>
    <circle cx="52" cy="300" r="12" fill="#fff" stroke="#2456bf" strokeWidth="6"/>
    <g transform="translate(411 51)"><path d="M0 0a32 32 0 1 1 64 0q0 24-32 56Q0 24 0 0" fill="#1c51c3" /><circle cx="32" cy="0" r="13" fill="#f1f7ff"/></g>
  </svg>
}

export function TrackingPage({ signIn }: { signIn: () => void }) {
  const [number, setNumber] = useState('')
  const { data, error, refresh } = useData<Tracking>(number ? 'tracking/' + encodeURIComponent(number) : null, undefined, 30000)
  return <div className="public">
    <header className="row"><Brand /><button onClick={signIn}><LogIn />Staff sign in</button></header>
    <main>
      <section className={'hero' + (number ? ' compact' : '')}>
        <div><div className="eyebrow"><span />Shipment tracking</div>
          <h1>Track your shipment<span>.</span></h1>
          <p>Enter your tracking number to see the latest status and estimated delivery time.</p>
          <form className="lookup" onSubmit={event => {
            event.preventDefault()
            const value = new FormData(event.currentTarget).get('number')!.toString().trim()
            if (value === number) refresh()
            else setNumber(value)
          }}>
            <PackageSearch /><input aria-label="Tracking number" name="number" placeholder="Enter tracking number" required pattern=".*\S.*" maxLength={50} />
            <button className="primary">Track <ArrowRight /></button>
          </form>
        </div><Parcel />
      </section>
      {number && <section className="card result" aria-live="polite">
        {!data ? <Notice error={error} /> : <>
          <div className="row"><div><RouteLine from={data.originCity} to={data.destinationCity} /><small>{data.trackingNumber}</small></div>
            <Badge status={data.status} /><button className="icon" aria-label="Refresh" onClick={refresh}><RefreshCw /></button></div>
          {data.status !== 'Cancelled' && data.status !== 'Delivered' && <p>Estimated delivery · {stamp(data.estimatedDeliveryDate)}</p>}
          <ol>{[...data.history].reverse().map((item, i) => <li key={i}><b>{label(item.status)}</b><small>{stamp(item.changedAt)}</small></li>)}</ol>
        </>}
      </section>}
      <section className="faq"><h2>Tracking help</h2><div>
        {[
          ['Where can I find my tracking number?', 'Look for a code starting with LA- in your shipment confirmation, or ask the sender for it.'],
          ['How often does tracking update?', 'The timeline updates when the driver or dispatcher records a new status. This page checks every 30 seconds.'],
          ['What if my shipment is delayed?', 'A delay means the delivery is running behind schedule. Contact the sender for a revised estimate.'],
        ].map(([q,a]) => <details key={q}><summary>{q}<ChevronDown /></summary><p>{a}</p></details>)}
      </div></section>
    </main>
  </div>
}
