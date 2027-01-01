import { useEffect, useRef, useState, type ReactNode } from 'react'
import { ArrowRight, Box, X } from 'lucide-react'
import { fields, label, message, type Status } from './api'

export function Brand() {
  return <span className="brand"><span className="mark"><Box size={25} /></span>Logistics<span>AI</span></span>
}

export function Badge({ status }: { status: Status }) {
  return <span className={'badge ' + status}><i />{label(status)}</span>
}

export function RouteLine({ from, to }: { from: string; to: string }) {
  return <span className="route">{from}<ArrowRight size={15} />{to}</span>
}

export function Notice({ error }: { error?: string }) {
  return error ? <p role="alert" className="error">{error}</p> : <p role="status">Loading…</p>
}

export function Modal({ title, close, children }: { title: string; close: () => void; children: ReactNode }) {
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const dialog = ref.current!
    dialog.showModal()
    return () => dialog.close()
  }, [])
  return <dialog ref={ref} onCancel={close} aria-label={title}>
    <header className="row"><h2>{title}</h2><button className="icon" aria-label="Close" onClick={close}><X /></button></header>
    {children}
  </dialog>
}

export function Form({ children, submit, action, className = '' }: {
  children: ReactNode; submit: (values: Record<string, string>) => Promise<void>; action: ReactNode; className?: string
}) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  return <form className={className} onSubmit={async event => {
    event.preventDefault()
    if (busy) return
    setBusy(true)
    setError('')
    try { await submit(fields(event.currentTarget)) }
    catch (e) { setError(message(e)) }
    finally { setBusy(false) }
  }}>
    {children}
    {error && <Notice error={error} />}
    <button disabled={busy} className="primary">{busy ? 'Please wait…' : action}</button>
  </form>
}

export function Field({ name, title, value, type = 'text', max = 100, optional, min }: {
  name: string; title: string; value?: string | number | null; type?: string; max?: number; optional?: boolean; min?: number
}) {
  return <label>{title}<input name={name} type={type} defaultValue={value ?? ''} required={!optional}
    maxLength={max} minLength={min} min={type === 'number' ? 0.01 : undefined}
    step={type === 'number' ? '0.01' : undefined} /></label>
}
