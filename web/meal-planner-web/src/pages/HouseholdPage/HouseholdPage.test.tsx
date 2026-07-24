import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import type { HouseholdState } from '../../api/householdTypes'
import {
  cancelInvitation,
  getHousehold,
  inviteToHousehold,
  leaveHousehold,
  respondToInvitation,
} from '../../api/householdClient'
import { HouseholdPage } from './HouseholdPage'

vi.mock('../../api/householdClient', () => ({
  getHousehold: vi.fn(),
  inviteToHousehold: vi.fn(),
  respondToInvitation: vi.fn(),
  cancelInvitation: vi.fn(),
  leaveHousehold: vi.fn(),
}))

const mockedGet = vi.mocked(getHousehold)
const mockedInvite = vi.mocked(inviteToHousehold)
const mockedRespond = vi.mocked(respondToInvitation)
const mockedLeave = vi.mocked(leaveHousehold)

function state(overrides: Partial<HouseholdState> = {}): HouseholdState {
  return {
    hasHousehold: true,
    members: [{ userId: 'me', email: 'moi@exemple.fr', displayName: 'Moi', isMe: true }],
    incomingInvitations: [],
    outgoingInvitations: [],
    ...overrides,
  }
}

async function renderPage(initial: HouseholdState) {
  const user = userEvent.setup()
  mockedGet.mockResolvedValue(initial)
  render(<HouseholdPage />)
  await screen.findByRole('heading', { name: 'Membres' })
  return user
}

describe('HouseholdPage', () => {
  beforeEach(() => {
    mockedGet.mockReset()
    mockedInvite.mockReset()
    mockedRespond.mockReset()
    mockedLeave.mockReset()
  })

  it('displays the members of the household', async () => {
    await renderPage(
      state({
        members: [
          { userId: 'me', email: 'moi@exemple.fr', displayName: 'Moi', isMe: true },
          { userId: 'p2', email: 'conjoint@exemple.fr', displayName: 'Conjoint', isMe: false },
        ],
      }),
    )

    expect(screen.getByText(/Conjoint \(conjoint@exemple\.fr\)/)).toBeInTheDocument()
  })

  it('invites a person by email', async () => {
    const user = await renderPage(state())
    mockedInvite.mockResolvedValue()

    await user.type(screen.getByLabelText(/Email de la personne/), 'conjoint@exemple.fr')
    await user.click(screen.getByRole('button', { name: 'Inviter' }))

    expect(mockedInvite).toHaveBeenCalledWith('conjoint@exemple.fr')
    expect(await screen.findByText(/Invitation envoyée à conjoint@exemple\.fr/)).toBeInTheDocument()
  })

  it('accepts an incoming invitation', async () => {
    const user = await renderPage(
      state({
        hasHousehold: false,
        incomingInvitations: [{ id: 'inv-1', email: 'chef@exemple.fr', displayName: 'Chef' }],
      }),
    )
    mockedRespond.mockResolvedValue()

    await user.click(screen.getByRole('button', { name: 'Accepter' }))

    expect(mockedRespond).toHaveBeenCalledWith('inv-1', true)
    expect(await screen.findByText(/Vous avez rejoint le foyer/)).toBeInTheDocument()
  })

  it('surfaces an error when an action fails', async () => {
    const user = await renderPage(state())
    mockedInvite.mockRejectedValue(new Error('Aucun utilisateur ne correspond à cet email.'))

    await user.type(screen.getByLabelText(/Email de la personne/), 'inconnu@exemple.fr')
    await user.click(screen.getByRole('button', { name: 'Inviter' }))

    expect(
      await screen.findByText(/Aucun utilisateur ne correspond à cet email/),
    ).toBeInTheDocument()
  })

  it('leaves the household after confirmation', async () => {
    const user = await renderPage(state())
    mockedLeave.mockResolvedValue()

    await user.click(screen.getByRole('button', { name: 'Quitter le foyer' }))
    await user.click(screen.getByRole('button', { name: 'Oui, quitter' }))

    expect(mockedLeave).toHaveBeenCalled()
    expect(await screen.findByText(/Vous avez quitté le foyer/)).toBeInTheDocument()
  })
})
