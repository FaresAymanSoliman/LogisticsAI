import { useEffect, useState } from 'react'

export type Role = 'Admin' | 'Manager' | 'Driver'
export type Session = { id: number; fullName: string; role: Role; token: string; expires: string }
export type Status = 'Pending' | 'Assigned' | 'PickedUp' | 'InTransit' | 'Delayed' | 'Delivered' | 'Cancelled'

export const statuses: Status[] = ['Pending', 'Assigned', 'PickedUp', 'InTransit', 'Delayed', 'Delivered', 'Cancelled']
export const label = (value: string) => value.replace(/([a-z])([A-Z])/g, '$1 $2')
export const stamp = (value: string) => new Date(value).toLocaleString(undefined, {
  month: 'short', day: 'numeric', year: 'numeric', hour: 'numeric', minute: '2-digit',
})
export const message = (error: unknown) => error instanceof Error ? error.message : 'Something went wrong.'
export const fields = (form: HTMLFormElement) => Object.fromEntries(new FormData(form)) as Record<string, string>

export async function request<T>(path: string, session?: Session, data?: object, method = 'POST'): Promise<T> {
  const headers = new Headers()
  if (session) headers.set('Authorization', 'Bearer ' + session.token)
  if (data) headers.set('Content-Type', 'application/json')
  const response = await fetch('/api/' + path, {
    method: data ? method : 'GET', headers, body: data && JSON.stringify(data), cache: 'no-store',
  })
  if (!response.ok) {
    if (response.status === 401 && session) window.dispatchEvent(new Event('session-end'))
    const problem = await response.json().catch(() => ({}))
    const validation = Object.values(problem.errors || {}).flat().join(' ')
    const fallback: Record<number, string> = {
      401: session ? 'Sign in again.' : 'Check your email and password.',
      403: 'You do not have access to this page.',
      404: path.startsWith('tracking/') ? 'No shipment found. Check the tracking number.' : 'Record not found.',
      429: 'Too many requests. Try again in a minute.',
    }
    throw new Error(validation || problem.detail || fallback[response.status] || 'Service unavailable. Try again.')
  }
  return response.status === 204 ? undefined as T : response.json()
}

export function useData<T>(path: string | null, session?: Session, interval = 0) {
  const [state, setState] = useState<{ path?: string; data?: T; error?: string }>({})
  const [revision, setRevision] = useState(0)
  useEffect(() => {
    if (!path) return
    let current = true
    function load() {
      request<T>(path!, session)
        .then(data => { if (current) setState({ path: path!, data }) })
        .catch(e => { if (current) setState({ path: path!, error: message(e) }) })
    }
    load()
    const timer = interval ? window.setInterval(load, interval) : undefined
    return () => { current = false; window.clearInterval(timer) }
  }, [path, session, revision, interval])
  return { ...(state.path === path ? state : {}), refresh: () => setRevision(n => n + 1) }
}
