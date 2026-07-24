import { beforeEach, describe, expect, it, vi } from 'vitest'

import type { HouseholdState } from './householdTypes'
import { apiFetch } from './client'
import {
  cancelInvitation,
  getHousehold,
  inviteToHousehold,
  leaveHousehold,
  respondToInvitation,
} from './householdClient'

vi.mock('./client', () => ({ apiFetch: vi.fn() }))

const mockedFetch = vi.mocked(apiFetch)

function jsonResponse(status: number, body: unknown): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

const emptyState: HouseholdState = {
  hasHousehold: false,
  members: [],
  incomingInvitations: [],
  outgoingInvitations: [],
}

describe('householdClient', () => {
  beforeEach(() => {
    mockedFetch.mockReset()
  })

  it('loads the household state', async () => {
    const state: HouseholdState = {
      ...emptyState,
      hasHousehold: true,
      members: [{ userId: 'u1', email: 'a@b.fr', displayName: 'Alice', isMe: true }],
    }
    mockedFetch.mockResolvedValue(jsonResponse(200, state))

    const result = await getHousehold()

    expect(result).toEqual(state)
    expect(mockedFetch.mock.calls[0][0]).toBe('/api/meals/household')
  })

  it('posts the invitee email when inviting', async () => {
    mockedFetch.mockResolvedValue(new Response(null, { status: 204 }))

    await inviteToHousehold('parent2@exemple.fr')

    expect(mockedFetch.mock.calls[0][0]).toBe('/api/meals/household/invitations')
    const body = JSON.parse(mockedFetch.mock.calls[0][1]?.body as string)
    expect(body).toEqual({ email: 'parent2@exemple.fr' })
  })

  it('surfaces the ProblemDetails message when inviting fails', async () => {
    mockedFetch.mockResolvedValue(
      jsonResponse(409, { detail: 'Cette personne appartient déjà à un foyer.' }),
    )

    await expect(inviteToHousehold('busy@exemple.fr')).rejects.toThrow(
      'Cette personne appartient déjà à un foyer.',
    )
  })

  it('posts the acceptance to the respond endpoint', async () => {
    mockedFetch.mockResolvedValue(new Response(null, { status: 204 }))

    await respondToInvitation('inv-1', true)

    expect(mockedFetch.mock.calls[0][0]).toBe('/api/meals/household/invitations/inv-1/respond')
    const body = JSON.parse(mockedFetch.mock.calls[0][1]?.body as string)
    expect(body).toEqual({ accept: true })
  })

  it('deletes the invitation when cancelling', async () => {
    mockedFetch.mockResolvedValue(new Response(null, { status: 204 }))

    await cancelInvitation('inv-2')

    expect(mockedFetch.mock.calls[0][0]).toBe('/api/meals/household/invitations/inv-2')
    expect(mockedFetch.mock.calls[0][1]?.method).toBe('DELETE')
  })

  it('posts to the leave endpoint', async () => {
    mockedFetch.mockResolvedValue(new Response(null, { status: 204 }))

    await leaveHousehold()

    expect(mockedFetch.mock.calls[0][0]).toBe('/api/meals/household/leave')
    expect(mockedFetch.mock.calls[0][1]?.method).toBe('POST')
  })
})
