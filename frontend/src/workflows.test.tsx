// @vitest-environment jsdom
import { afterEach, expect, test, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { TrackingPage } from './Tracking'
import { Shipments } from './Shipments'
import { Customers } from './Customers'
import type { Session } from './api'

// jsdom lacks the native dialog methods. Only visibility is relevant to these tests.
HTMLDialogElement.prototype.showModal ??= function () { this.open = true }
HTMLDialogElement.prototype.close ??= function () { this.open = false }

const manager: Session = { id: 1, role: 'Manager', token: 'fixture', fullName: 'Operator', expires: '' }
const driver: Session = { ...manager, id: 2, role: 'Driver' }
const job = {
  id: 5, trackingNumber: 'LA-ABC', originCity: 'Cairo', destinationCity: 'Giza', customer: 'Example',
  createdAt: '2027-01-01T00:00:00Z', estimatedDeliveryDate: '2027-01-02T00:00:00Z',
  shippingMethod: 'Express', status: 'InTransit', history: [], predictions: [], assignments: [],
  rowVersion: 'version1', weightKg: 120,
}

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
  location.hash = ''
})

test('public lookup renders only the public timeline and sends no staff token', async () => {
  const fetch = vi.fn().mockResolvedValue(Response.json({
    ...job, status: 'Delayed', history: [{ status: 'Delayed', changedAt: job.createdAt, note: 'Private reason' }],
  }))
  vi.stubGlobal('fetch', fetch)
  render(<TrackingPage signIn={() => {}} />)
  fireEvent.change(screen.getByLabelText('Tracking number'), { target: { value: job.trackingNumber } })
  fireEvent.click(screen.getByRole('button', { name: 'Track' }))
  await screen.findByText('LA-ABC')
  expect(screen.getAllByText('Delayed')).toHaveLength(2)
  expect(screen.queryByText('Private reason')).toBeNull()
  expect(screen.queryByText('Example')).toBeNull()
  expect(fetch.mock.calls[0][0]).toBe('/api/tracking/LA-ABC')
  expect(fetch.mock.calls[0][1].headers.has('Authorization')).toBe(false)
})

test('driver sees delivery and delay actions without dispatch controls', async () => {
  location.hash = 'shipments/5'
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(Response.json(job)))
  render(<Shipments session={driver} />)
  await screen.findByText('Confirm delivery')
  expect(screen.getByText('Report delay')).toBeTruthy()
  expect(screen.queryByText('Cancel shipment')).toBeNull()
  expect(screen.queryByText('Run prediction')).toBeNull()
  expect(screen.queryByText('Edit shipment')).toBeNull()
})

test('dispatch filters unavailable and undersized vehicles before assignment', async () => {
  location.hash = 'shipments/5'
  const fetch = vi.fn(async (url: string) => {
    if (url.endsWith('/drivers')) return Response.json([
      { id: 1, fullName: 'Available', isActive: true, accountActive: true },
      { id: 2, fullName: 'Occupied', isActive: true, accountActive: true, shipmentId: 6 },
    ])
    if (url.endsWith('/vehicles')) return Response.json([
      { id: 1, plateNumber: 'FIT', capacityKg: 120, isActive: true },
      { id: 2, plateNumber: 'SMALL', capacityKg: 119, isActive: true },
      { id: 3, plateNumber: 'OFFLINE', capacityKg: 500, isActive: false },
    ])
    return Response.json({ ...job, status: 'Pending' })
  })
  vi.stubGlobal('fetch', fetch)
  render(<Shipments session={manager} />)
  fireEvent.click(await screen.findByText('Assign shipment'))
  await screen.findByText(/FIT/)
  expect(screen.queryByText(/SMALL|OFFLINE|Occupied/)).toBeNull()
  expect(screen.getByText(/Available/)).toBeTruthy()
})

test('high risk dashboard link requests the server-side open risk filter', async () => {
  location.hash = 'shipments/HighRisk'
  const fetch = vi.fn().mockResolvedValue(Response.json({ items: [], total: 0, size: 20 }))
  vi.stubGlobal('fetch', fetch)
  render(<Shipments session={manager} />)
  await screen.findByText('No shipments found.')
  expect(fetch.mock.calls[0][0]).toContain('highRisk=true')
  expect(fetch.mock.calls[0][1].headers.get('Authorization')).toBe('Bearer fixture')
})

test('customer search matches text ignoring case and restores all rows when cleared', async () => {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue(Response.json([
    { id: 1, fullName: 'Alex' }, { id: 2, fullName: 'Sam' },
  ])))
  render(<Customers session={manager} />)
  await screen.findByText('Alex')
  const search = screen.getByRole('searchbox')
  fireEvent.change(search, { target: { value: 'SAM' } })
  await waitFor(() => expect(screen.queryByText('Alex')).toBeNull())
  expect(screen.getByText('Sam')).toBeTruthy()
  fireEvent.change(search, { target: { value: '' } })
  expect(screen.getByText('Alex')).toBeTruthy()
})
