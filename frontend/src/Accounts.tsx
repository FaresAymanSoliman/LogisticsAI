import type { Role, Session } from './api'
import { Directory } from './Directory'
import { Field } from './shared'

type Account = { id: number; fullName: string; email: string; role: Role; isActive: boolean }

export function Accounts({ session }: { session: Session }) {
  return <Directory<Account> session={session} path="users" title="Staff accounts" singular="account"
    columns={['Full name', 'Email', 'Role', 'Status']}
    values={user => [<b>{user.fullName}</b>, user.email, user.role, user.isActive ? 'Active' : 'Disabled']}
    editLabel={user => user.id === session.id ? undefined : user.isActive ? 'Disable account' : 'Enable account'}
    endpoint={user => 'users/' + user.id + '/activation'}
    save={(values, user) => user ? { isActive: !user.isActive } : values}
    editor={user => user ? <p>{user.isActive ? 'Disable' : 'Enable'} access for {user.fullName} ({user.email})?</p> : <>
      <Field title="Full name" name="fullName" max={150} />
      <Field title="Work email" name="email" type="email" max={255} />
      <Field title="Password · 12 or more characters" name="password" type="password" min={12} max={128} />
      <label>Role<select name="role"><option>Driver</option><option>Manager</option><option>Admin</option></select></label>
    </>} />
}
