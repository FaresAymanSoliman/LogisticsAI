import { useState } from 'react'
import { label, request, type Session, type Status } from './api'
import type { Shipment } from './Shipments'
import { Form, Modal } from './shared'

const transitions: Partial<Record<Status, Status[]>> = {
  Assigned: ['PickedUp'], PickedUp: ['InTransit'], InTransit: ['Delivered', 'Delayed'], Delayed: ['InTransit'],
}
const actions: Partial<Record<Status, string>> = {
  PickedUp: 'Confirm pickup', InTransit: 'Start transit', Delivered: 'Confirm delivery',
  Delayed: 'Report delay', Cancelled: 'Cancel shipment',
}

export function Progress({ session, job, refresh }: { session: Session; job: Shipment; refresh: () => void }) {
  const [next, select] = useState<Status>()
  if (['Delivered', 'Cancelled'].includes(job.status)) return null
  const choices = [...(transitions[job.status] ?? [])]
  if (session.role !== 'Driver') choices.push('Cancelled')
  const required = next === 'Delayed' || next === 'Cancelled'
  return <div className="row">
    {choices.map((s, i) => <button key={s} className={i === 0 && s !== 'Cancelled' ? 'primary' : ''}
      onClick={() => select(s)}>{job.status === 'Delayed' && s === 'InTransit' ? 'Resume transit' : actions[s]}</button>)}
    {next && <Modal title={actions[next]!} close={() => select(undefined)}>
      <Form action="Confirm change" submit={async values => {
        await request('shipments/' + job.id + '/status', session, { status: next, note: values.note, rowVersion: job.rowVersion })
        select(undefined)
        if (next === 'Delivered' && session.role === 'Driver') location.hash = 'shipments'
        else refresh()
      }}>
        <p>{label(job.status)} → {label(next)}{['Delivered', 'Cancelled'].includes(next) && '. This will close the shipment.'}</p>
        <label>{required ? 'Reason' : 'Note (optional)'}<textarea name="note" maxLength={1000} required={required} /></label>
      </Form>
    </Modal>}
  </div>
}
