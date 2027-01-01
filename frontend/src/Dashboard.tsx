import { AlertTriangle, ArrowUpRight, Boxes, ChartNoAxesColumn, LayoutDashboard, Plus, Truck } from 'lucide-react'
import { label, statuses, useData, type Session, type Status } from './api'
import { Badge, Notice, RouteLine } from './shared'
import './dashboard.css'

type Summary = {
  total: number; byStatus: Record<Status, number>; assigned: number; drivers: number; vehicles: number
  highRisk: number; days: { date: string; created: number; delivered: number }[]
}
type Recent = { items: {
  id: number; originCity: string; destinationCity: string; status: Status; customer: string
  prediction?: { riskLevel: string; modelVersion: string }
}[] }

export { LayoutDashboard }

export function Dashboard({ session }: { session: Session }) {
  const { data, error } = useData<Summary>('dashboard', session, 30000)
  const recent = useData<Recent>('shipments?size=5', session, 30000)
  if (!data) return <Notice error={error} />
  const max = Math.max(1, ...data.days.flatMap(d => [d.created, d.delivered]))
  const metrics = [
    { title: 'Total shipments', count: data.total, icon: Boxes, link: '#shipments' },
    { title: 'In transit', count: data.byStatus.InTransit, icon: Truck, link: '#shipments/InTransit' },
    { title: 'Delayed', count: data.byStatus.Delayed, icon: AlertTriangle, link: '#shipments/Delayed' },
    { title: 'High risk', count: data.highRisk, icon: ChartNoAxesColumn, link: '#shipments' },
  ]
  return <div className="stack overview">
    <div className="row"><div><h1>Operations overview</h1><small>All shipments · Updates every 30 seconds</small></div>
      <a className="button primary" href="#shipments/new"><Plus />New shipment</a></div>
    <div className="metrics">{metrics.map(({ title, count, icon: Icon, link }) =>
      <a className="card metric" key={title} href={link}>
        <div className="row"><span><Icon />{title}</span><ArrowUpRight /></div><strong>{count.toLocaleString()}</strong>
      </a>)}</div>
    <div className="reports">
      <section className="card stack">
        <div className="row"><h2>Shipment activity</h2><small>Last 7 days · UTC</small></div>
        <div className="legend"><span>Created</span><span>Delivered</span></div>
        <div className="chart">
          {data.days.map(day => <div key={day.date} className="day">
            <div className="bars">{(['created', 'delivered'] as const).map(key =>
              <div key={key} style={{ height: (day[key] / max * 100) + '%' }}
                title={day[key] + ' ' + key} aria-label={day[key] + ' ' + key}>{day[key] > 0 && <b>{day[key]}</b>}</div>
            )}</div>
            <small>{new Date(day.date).toLocaleDateString('en', { weekday: 'short', timeZone: 'UTC' })}</small>
          </div>)}
        </div>
      </section>
      <section className="card stack">
        <h2>Fleet utilization</h2>
        {(['drivers', 'vehicles'] as const).map(key => <a className="utilization" href={'#' + key} key={key}>
          <div className="row"><b>{key === 'drivers' ? 'Drivers' : 'Vehicles'}</b><span>{data.assigned} / {data[key]}</span></div>
          <progress value={data.assigned} max={data[key] || 1} />
          <small>{Math.max(0, data[key] - data.assigned)} available</small>
        </a>)}
        <small>Delayed shipments retain their resources.</small>
      </section>
    </div>
    <section className="card stack">
      <h2>Shipments by status</h2>
      <div className="distribution">{statuses.map(s => <a key={s} href={'#shipments/' + s}>
        <small>{label(s)}</small>{data.byStatus[s]}</a>)}</div>
    </section>
    <section className="card stack">
      <div className="row"><h2>Recent shipments</h2><a href="#shipments">View all →</a></div>
      {!recent.data ? <Notice error={recent.error} /> : !recent.data.items.length
        ? <p>Start by adding a <a href="#customers">customer</a>, then create a shipment.</p>
        : recent.data.items.map(job => <a key={job.id} href={'#shipments/' + job.id} className="row recent">
          <div><RouteLine from={job.originCity} to={job.destinationCity} /><small>{job.customer}</small></div>
          <div className="row">{job.prediction && <small>
            {job.prediction.modelVersion.startsWith('demo-') && 'Demo · '}{job.prediction.riskLevel} risk
          </small>}<Badge status={job.status} /></div>
        </a>)}
      <small>High risk counts open shipments by latest score. Demo scores use simulated data.</small>
    </section>
  </div>
}
