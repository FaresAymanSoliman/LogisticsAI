import { Activity } from 'lucide-react'
import { request, stamp, type Session } from './api'
import type { Shipment } from './Shipments'
import { Form } from './shared'

export type Prediction = { riskLevel: string; delayProbability: number; modelVersion: string; predictedAt: string }

export function Predictions({ session, job, refresh }: { session: Session; job: Shipment; refresh: () => void }) {
  const open = !['Delivered', 'Cancelled'].includes(job.status)
  return <section className="card stack">
    <div className="row"><h2>Delay predictions</h2>
      {open && <Form action={<><Activity />Run prediction</>} submit={async () => {
        await request('shipments/' + job.id + '/predictions', session, {})
        refresh()
      }}><></></Form>}
    </div>
    {!job.predictions.length && <p>No prediction recorded. Check that the Python service is running.</p>}
    {job.predictions.some(p => p.modelVersion.startsWith('demo-')) &&
      <p>Demo scores use simulated data. They have no validated accuracy for real shipments.</p>}
    {job.predictions.map((p, i) => <div className="row" key={i}>
      <b>{p.riskLevel} risk · {(100 * p.delayProbability).toFixed(1)}%</b>
      <small>{stamp(p.predictedAt)} · {p.modelVersion}</small>
    </div>)}
  </section>
}
