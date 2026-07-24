import type { HouseholdState } from './householdTypes'
import { apiFetch } from './client'

interface ProblemDetails {
  title?: string
  detail?: string
  errors?: Record<string, string[]>
}

/** Extrait un message lisible d'une réponse d'erreur ProblemDetails de l'API. */
async function readError(response: Response, fallback: string): Promise<string> {
  try {
    const problem = (await response.json()) as ProblemDetails
    const firstValidation = problem.errors && Object.values(problem.errors)[0]?.[0]
    return problem.detail ?? firstValidation ?? problem.title ?? fallback
  } catch {
    return fallback
  }
}

export async function getHousehold(signal?: AbortSignal): Promise<HouseholdState> {
  const response = await apiFetch('/api/meals/household', { signal })

  if (!response.ok) {
    throw new Error(await readError(response, 'Le chargement du foyer a échoué.'))
  }

  return (await response.json()) as HouseholdState
}

export async function inviteToHousehold(email: string, signal?: AbortSignal): Promise<void> {
  const response = await apiFetch('/api/meals/household/invitations', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email }),
    signal,
  })

  if (!response.ok) {
    throw new Error(await readError(response, "L'invitation a échoué."))
  }
}

export async function respondToInvitation(
  id: string,
  accept: boolean,
  signal?: AbortSignal,
): Promise<void> {
  const response = await apiFetch(`/api/meals/household/invitations/${id}/respond`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ accept }),
    signal,
  })

  if (!response.ok) {
    throw new Error(await readError(response, 'La réponse à l\'invitation a échoué.'))
  }
}

export async function cancelInvitation(id: string, signal?: AbortSignal): Promise<void> {
  const response = await apiFetch(`/api/meals/household/invitations/${id}`, {
    method: 'DELETE',
    signal,
  })

  if (!response.ok) {
    throw new Error(await readError(response, "L'annulation de l'invitation a échoué."))
  }
}

export async function leaveHousehold(signal?: AbortSignal): Promise<void> {
  const response = await apiFetch('/api/meals/household/leave', { method: 'POST', signal })

  if (!response.ok) {
    throw new Error(await readError(response, 'La sortie du foyer a échoué.'))
  }
}
