import { useState } from 'react'
import { Truck } from 'lucide-react'
import { request, useData, type Session } from './api'
import type { Shipment } from './Shipments'
import type { Driver } from './Drivers'
import type { Vehicle } from './Vehicles'
import { Form, Modal, Notice } from './shared'

type Props = { session: Session; job: Shipment; refresh: () => void }

function Allocation({ session, job, refresh, close }: Props & { close: () => void }) {
  const drivers = useData<Driver[]>('drivers', session)
  const vehicles = useData<Vehicle[]>('vehicles', session)
  const active = job.assignments.find(a => !a.releasedAt)
  if (!drivers.data || !vehicles.data) return <Notice error={drivers.error || vehicles.error} />
  const available = (r: Driver | Vehicle) => r.isActive && (!r.shipmentId || r.shipmentId === job.id)
  const people = drivers.data.filter(d => available(d) && d.accountActive)
  const fleet = vehicles.data.filter(v => available(v) && v.capacityKg >= job.weightKg)
  if (!people.length || !fleet.length) return <p>No available driver or vehicle for {job.weightKg} kg.
    Check <a href="#drivers">drivers</a> and <a href="#vehicles">vehicles</a>.</p>
  return <Form action={active ? 'Confirm reassignment' : 'Assign shipment'} submit={async values => {
    await request('shipments/' + job.id + '/assignments', session, {
      rowVersion: job.rowVersion, driverId: Number(values.driver), vehicleId: Number(values.vehicle), note: values.note,
    })
    close()
    refresh()
  }}>
    {active && <p>Change the driver, vehicle or both. The shipment will stay delayed.</p>}
    <label>Driver<select name="driver" required defaultValue={active?.driverId ?? ''}>
      <option disabled value="">Select driver</option>
      {people.map(d => <option key={d.id} value={d.id}>{d.fullName} · {d.licenseNumber}</option>)}
    </select></label>
    <label>Vehicle for {job.weightKg} kg<select name="vehicle" required defaultValue={active?.vehicleId ?? ''}>
      <option disabled value="">Select vehicle</option>
      {fleet.map(v => <option key={v.id} value={v.id}>{v.plateNumber} · {v.vehicleType} · {v.capacityKg} kg</option>)}
    </select></label>
    <label>{active ? 'Reassignment reason' : 'Internal note (optional)'}<textarea required={!!active} name="note" maxLength={1000} /></label>
  </Form>
}

export function Dispatch(props: Props) {
  const [open, setOpen] = useState(false)
  const title = props.job.status === 'Delayed' ? 'Reassign shipment' : 'Assign shipment'
  return <>
    <button className="primary" onClick={() => setOpen(true)}><Truck />{title}</button>
    {open && <Modal title={title} close={() => setOpen(false)}>
      <Allocation {...props} close={() => setOpen(false)} />
    </Modal>}
  </>
}
