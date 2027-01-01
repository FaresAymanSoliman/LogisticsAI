import type { Session } from './api'
import { Directory } from './Directory'
import { Field } from './shared'

export type Customer = { id: number; fullName: string; phoneNumber: string; address: string; email?: string }

export function Customers({ session }: { session: Session }) {
  return <Directory<Customer> session={session} path="customers" title="Customers" singular="customer"
    columns={['Customer', 'Phone', 'Email', 'Address']}
    values={c => [<b>{c.fullName}</b>, c.phoneNumber, c.email || '—', c.address]}
    save={values => ({ ...values, email: values.email || null })}
    editor={c => <>
      <Field name="fullName" title="Full name" value={c?.fullName} max={150} />
      <Field name="phoneNumber" title="Phone number" type="tel" value={c?.phoneNumber} max={30} />
      <Field name="email" title="Email (optional)" type="email" value={c?.email} max={255} optional />
      <Field name="address" title="Address" value={c?.address} max={500} />
    </>} />
}
