import { useState, type ReactNode } from 'react'
import { Plus, Search } from 'lucide-react'
import { request, useData, type Session } from './api'
import { Form, Modal, Notice } from './shared'
import './directory.css'

type RecordRow = { id: number }
type DirectoryProps<T> = {
  session: Session; title: string; singular: string; path: string; columns: string[]
  values: (item: T) => ReactNode[]
  editor: (item?: T) => ReactNode
  save?: (values: Record<string, string>, item?: T) => object
  editLabel?: (item: T) => string | undefined
  onSaved?: () => void
  endpoint?: (item: T) => string
}

export function Directory<T extends RecordRow>({ session, title, singular, path, columns, values,
  editor, save, editLabel, endpoint, onSaved }: DirectoryProps<T>) {
  const { data, error, refresh } = useData<T[]>(path, session)
  const [query, setQuery] = useState('')
  const [selected, select] = useState<T | 'new'>()
  const item = selected === 'new' ? undefined : selected
  const term = query.trim().toLowerCase()
  const rows = data?.filter(row => !term || Object.values<unknown>(row).some(v =>
    typeof v === 'string' && v.toLowerCase().includes(term)))
  const action = item ? editLabel?.(item) || 'Save changes' : 'Add ' + singular
  return <div className="stack">
    <div className="row"><h1>{title}</h1><button className="primary" onClick={() => select('new')}><Plus />Add {singular}</button></div>
    <div className="card table-card">
      <div className="toolbar"><label className="search"><Search /><input type="search" aria-label={'Search ' + title}
        placeholder={'Search ' + title.toLowerCase()} value={query} onChange={e => setQuery(e.target.value)} /></label></div>
      {!rows ? <Notice error={error} /> : rows.length === 0 ? <p className="empty">{query ? 'No matches.' : 'No records yet.'}</p>
        : <div className="scroll"><table>
          <thead><tr>{columns.map(c => <th key={c}>{c}</th>)}<th>Actions</th></tr></thead>
          <tbody>{rows.map(row => {
            const text = editLabel ? editLabel(row) : 'Edit'
            return <tr key={row.id}>{values(row).map((cell,i) => <td key={i}>{cell}</td>)}
              <td>{text && <button onClick={() => select(row)}>{text}</button>}</td></tr>
          })}</tbody>
        </table></div>}
    </div>
    {selected && <Modal title={item ? editLabel?.(item) || 'Edit ' + singular : action} close={() => select(undefined)}>
      <Form action={action} submit={async data => {
        const url = item ? endpoint?.(item) ?? path + '/' + item.id : path
        await request(url, session, save ? save(data, item) : data, item ? 'PUT' : 'POST')
        onSaved?.()
        select(undefined)
        refresh()
      }}>{editor(item)}</Form>
    </Modal>}
  </div>
}
