import { useState } from 'react'
import { ArrowLeft, ArrowRight, ChevronLeft, ChevronRight, Plus, RefreshCw, Search } from 'lucide-react'
import { label, request, stamp, statuses, useData, type Session, type Status } from './api'
import { Badge, Field, Form, Modal, Notice, RouteLine } from './shared'
import type { Customer } from './Customers'
import { Predictions, type Prediction } from './Predictions'
import { Progress } from './Progress'
import { Dispatch } from './Dispatch'
import './shipments.css'

type Job = {
  id: number; trackingNumber: string; status: Status; customer: string; originCity: string
  destinationCity: string; shippingMethod: string; weightKg: number; estimatedDeliveryDate: string
  prediction?: Prediction
  driver?: string; plateNumber?: string
}
export type Shipment = Job & {
  customerId: number; rowVersion: string; phoneNumber: string; distanceKm: number
  originAddress: string; destinationAddress: string; createdAt: string
  predictions: Prediction[]
  history: { newStatus: Status; changedAt: string; note?: string }[]
  assignments: {
    id: number; driverId: number; vehicleId: number; driver: string; plateNumber: string
    assignedAt: string; releasedAt?: string; note?: string
  }[]
}
type List = { items: Job[]; total: number; size: number }
type Props = { session: Session }

function localTime(iso: string) {
  const date = new Date(iso)
  return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16)
}

function Editor({ session, job, close }: Props & { job?: Shipment; close: (saved?: boolean) => void }) {
  const { data, error } = useData<Customer[]>('customers', session)
  return <Modal title={job ? 'Edit shipment' : 'New shipment'} close={() => close()}>
    {!data ? <Notice error={error} /> : !data.length ? <p><a href="#customers">Add a customer</a> before creating a shipment.</p> :
      <Form action={job ? 'Save changes' : 'Create shipment'} submit={async values => {
        const payload = { ...values, customerId: Number(values.customerId), distanceKm: Number(values.distanceKm),
          weightKg: Number(values.weightKg), estimatedDeliveryDate: new Date(values.estimatedDeliveryDate).toISOString(),
          rowVersion: job?.rowVersion }
        const result = await request<{ id?: number }>(job ? 'shipments/' + job.id : 'shipments', session, payload, job ? 'PUT' : 'POST')
        close(true)
        if (result.id) location.hash = 'shipments/' + result.id
      }}>
        <label>Customer<select required name="customerId" defaultValue={job?.customerId ?? ''}>
          <option value="" disabled>Select customer</option>
          {data.map(c => <option key={c.id} value={c.id}>{c.fullName} · {c.phoneNumber}</option>)}
        </select></label>
        <div className="pair">
          <Field name="originCity" title="Origin city" value={job?.originCity} />
          <Field name="destinationCity" title="Destination city" value={job?.destinationCity} />
        </div>
        <Field name="originAddress" title="Pickup address" value={job?.originAddress} max={500} />
        <Field name="destinationAddress" title="Delivery address" value={job?.destinationAddress} max={500} />
        <div className="pair">
          <Field name="distanceKm" title="Distance (km)" type="number" value={job?.distanceKm} />
          <Field name="weightKg" title="Weight (kg)" type="number" value={job?.weightKg} />
        </div>
        <label>Shipping method<select name="shippingMethod" defaultValue={job?.shippingMethod}>
          <option>Standard</option><option>Express</option><option value="SameDay">Same day</option>
        </select></label>
        <label>Estimated delivery (local time)<input type="datetime-local" required name="estimatedDeliveryDate"
          min={localTime(new Date().toISOString())} defaultValue={job && localTime(job.estimatedDeliveryDate)} /></label>
      </Form>}
  </Modal>
}

function Detail({ session, id }: Props & { id: number }) {
  const { data: job, error, refresh } = useData<Shipment>('shipments/' + id, session)
  const [editing, setEditing] = useState(false)
  const dispatch = session.role !== 'Driver'
  const back = <a href="#shipments" className="route"><ArrowLeft />All shipments</a>
  if (!job) return <div className="stack">{back}<Notice error={error} /></div>
  return <div className="stack">
    <div className="row">{back}<button onClick={refresh}><RefreshCw />Refresh</button></div>
    <div className="row"><div><h1><RouteLine from={job.originCity} to={job.destinationCity} /></h1>
      <small className="code">{job.trackingNumber}</small></div><Badge status={job.status} /></div>
    <div className="row">
      {dispatch && ['Pending', 'Delayed'].includes(job.status) && <Dispatch session={session} job={job} refresh={refresh} />}
      <Progress session={session} job={job} refresh={refresh} />
    </div>
    <section className="card stack">
      <div className="row"><h2>Shipment details</h2>
        {dispatch && job.status === 'Pending' && <button onClick={() => setEditing(true)}>Edit shipment</button>}</div>
      <div className="facts">
        <div><small>Customer</small>{job.customer} · {job.phoneNumber}</div>
        <div><small>Estimated delivery</small>{stamp(job.estimatedDeliveryDate)}</div>
        <div><small>Service</small>{label(job.shippingMethod)} · {job.weightKg} kg · {job.distanceKm} km</div>
        <div><small>Pickup</small>{job.originAddress}, {job.originCity}</div>
        <div><small>Delivery</small>{job.destinationAddress}, {job.destinationCity}</div>
        <div><small>Created</small>{stamp(job.createdAt)}</div>
      </div>
    </section>
    <div className="pair">
      <section className="card stack"><h2>Status history</h2>
        {job.history.map((event, i) => <div key={i}>
          <Badge status={event.newStatus} /><small>{stamp(event.changedAt)}</small>
          {event.note && <p>{event.note}</p>}
        </div>)}
      </section>
      <section className="card stack"><h2>Assignments</h2>
        {!job.assignments.length && <p>No driver assigned yet.</p>}
        {job.assignments.map(a => <div key={a.id}><b>{a.driver} · {a.plateNumber}</b>
          <small>{stamp(a.assignedAt)} — {a.releasedAt ? stamp(a.releasedAt) : 'Active'}</small>
          {a.note && <p>{a.note}</p>}
        </div>)}
      </section>
    </div>
    {dispatch && <Predictions job={job} session={session} refresh={refresh} />}
    {editing && <Editor session={session} job={job} close={saved => { setEditing(false); if (saved) refresh() }} />}
  </div>
}

export function Shipments({ session }: Props) {
  const [, target] = location.hash.split('/')
  const id = Number(target)
  const [editing, setEditing] = useState(target === 'new')
  const [query, search] = useState('')
  const [status, filter] = useState<string>(target === 'HighRisk' && session.role !== 'Driver'
    ? 'HighRisk' : statuses.find(s => s === target) ?? '')
  const [page, go] = useState(1)
  const dispatch = session.role !== 'Driver'
  const params = new URLSearchParams({ page: String(page), search: query })
  if (status === 'HighRisk') params.set('highRisk', 'true')
  else if (status) params.set('status', status)
  const { data, error, refresh } = useData<List>(id ? null : 'shipments?' + params, session, 30000)
  if (id) return <Detail id={id} session={session} />
  return <div className="stack">
    <div className="row"><h1>{dispatch ? 'Shipments' : 'My assignment'}</h1>
      {dispatch ? <button className="primary" onClick={() => setEditing(true)}><Plus />New shipment</button>
        : <button onClick={refresh}><RefreshCw />Refresh</button>}</div>
    <section className="table-card card">
      {dispatch && <div className="toolbar">
        <label className="search"><Search /><input aria-label="Search shipments" placeholder="Tracking number, customer or city" type="search"
          maxLength={100} value={query} onChange={e => { search(e.target.value); go(1) }} /></label>
        <select aria-label="Filter by status" value={status} onChange={e => { filter(e.target.value); go(1) }}>
          <option value="">All statuses</option>
          <option value="HighRisk">High risk · open</option>
          {statuses.map(s => <option key={s} value={s}>{label(s)}</option>)}
        </select>
      </div>}
      {!data ? <Notice error={error} /> : <>
        {!data.items.length && <p className="empty">{dispatch ? 'No shipments found.' : 'You have no active assignment.'}</p>}
        {data.items.map(job => <a className="job" key={job.id} href={'#shipments/' + job.id}>
          <div><RouteLine from={job.originCity} to={job.destinationCity} /><small>{job.customer}</small></div>
          <div>{stamp(job.estimatedDeliveryDate)}<small>Estimated delivery</small></div>
          <div>{job.driver || 'Unassigned'}<small>{job.plateNumber || label(job.shippingMethod)}</small></div>
          <div><Badge status={job.status} />{dispatch && job.prediction && <small>
            {job.prediction.modelVersion.startsWith('demo-') && 'Demo · '}{job.prediction.riskLevel} risk
          </small>}</div><ArrowRight />
        </a>)}
        {dispatch && <footer className="row toolbar"><p>{data.total} {data.total === 1 ? 'shipment' : 'shipments'}</p><div className="row">
          <button aria-label="Previous page" onClick={() => go(page - 1)} disabled={page <= 1}><ChevronLeft /></button>{page}
          <button aria-label="Next page" onClick={() => go(page + 1)} disabled={page * data.size >= data.total}><ChevronRight /></button>
        </div></footer>}
      </>}
    </section>
    {dispatch && editing && <Editor session={session} close={() => { setEditing(false); if (target === 'new') location.hash = 'shipments' }} />}
  </div>
}
