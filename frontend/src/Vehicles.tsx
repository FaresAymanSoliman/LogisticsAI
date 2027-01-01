import type { Session } from './api'
import { Directory } from './Directory'
import { Field } from './shared'

export type Vehicle = {
  id: number; plateNumber: string; vehicleType: string; model?: string
  capacityKg: number; isActive: boolean; shipmentId: number | null
}

export function Vehicles({ session }: { session: Session }) {
  return <Directory<Vehicle> session={session} path="vehicles" title="Vehicles" singular="vehicle"
    columns={['Plate', 'Type', 'Model', 'Capacity', 'Availability']}
    values={v => [<b>{v.plateNumber}</b>, v.vehicleType, v.model || '—', v.capacityKg + ' kg', v.shipmentId
      ? <a href={'#shipments/' + v.shipmentId}>Shipment #{v.shipmentId}</a> : v.isActive ? 'Available' : 'Inactive']}
    editLabel={v => v.shipmentId ? undefined : 'Edit vehicle'}
    save={({ active, ...data }) => ({ ...data, capacityKg: Number(data.capacityKg), isActive: active === 'yes' })}
    editor={v => <>
      <Field name="plateNumber" title="Plate number" value={v?.plateNumber} max={30} />
      <Field name="vehicleType" title="Vehicle type" value={v?.vehicleType} max={50} />
      <Field name="model" title="Model (optional)" value={v?.model} optional />
      <Field name="capacityKg" title="Capacity (kg)" value={v?.capacityKg} type="number" />
      <label>Status<select name="active" defaultValue={v?.isActive === false ? 'no' : 'yes'}>
        <option value="yes">Active</option><option value="no">Inactive</option>
      </select></label>
    </>} />
}
