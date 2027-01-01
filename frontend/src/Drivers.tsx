import { useData, type Session } from './api'
import { Directory } from './Directory'
import { Field, Notice } from './shared'

export type Driver = {
  id: number; fullName: string; phoneNumber: string; licenseNumber: string
  isActive: boolean; accountActive: boolean; shipmentId: number | null
}

export function Drivers({ session }: { session: Session }) {
  const accounts = useData<{ id: number; fullName: string; email: string }[]>('drivers/accounts', session)
  return <Directory<Driver> session={session} path="drivers" title="Drivers" singular="driver"
    columns={['Driver', 'License', 'Phone', 'Availability']}
    values={d => [<b>{d.fullName}</b>, d.licenseNumber, d.phoneNumber, d.shipmentId
      ? <a href={'#shipments/' + d.shipmentId}>Shipment #{d.shipmentId}</a>
      : !d.accountActive ? 'Account disabled' : d.isActive ? 'Available' : 'Inactive']}
    onSaved={accounts.refresh}
    save={({ active, ...data }, d) => d ? { ...data, isActive: active === 'yes' } : { ...data, userId: Number(data.userId) }}
    editor={d => <>
      {d ? <label>Profile status<select name="active" defaultValue={d.isActive ? 'yes' : 'no'}>
        <option value="yes">Active</option><option value="no">Inactive</option>
      </select></label> : <>
        {!accounts.data && <Notice error={accounts.error} />}
        <label>Driver account<select name="userId" required defaultValue="">
          <option value="" disabled>Select an account</option>
          {accounts.data?.map(u => <option key={u.id} value={u.id}>{u.fullName} · {u.email}</option>)}
        </select></label>
        {accounts.data?.length === 0 && <p>An administrator needs to add a Driver account first.</p>}
      </>}
      <Field name="licenseNumber" title="License number" value={d?.licenseNumber} max={50} />
      <Field name="phoneNumber" title="Phone number" type="tel" value={d?.phoneNumber} max={30} />
    </>} />
}
