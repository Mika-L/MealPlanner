import { useCallback, useEffect, useState } from 'react'

import type { HouseholdInvitation, HouseholdMember, HouseholdState } from '../../api/householdTypes'
import {
  cancelInvitation,
  getHousehold,
  inviteToHousehold,
  leaveHousehold,
  respondToInvitation,
} from '../../api/householdClient'

type Status = 'loading' | 'error' | 'idle'

function label(entry: HouseholdMember | HouseholdInvitation): string {
  return entry.displayName?.trim() ? `${entry.displayName} (${entry.email})` : entry.email
}

export function HouseholdPage() {
  const [household, setHousehold] = useState<HouseholdState | null>(null)
  const [status, setStatus] = useState<Status>('loading')
  const [email, setEmail] = useState('')
  const [notice, setNotice] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [confirmingLeave, setConfirmingLeave] = useState(false)

  const loadHousehold = useCallback((signal?: AbortSignal) => {
    setStatus('loading')
    setError(null)
    getHousehold(signal)
      .then((state) => {
        setHousehold(state)
        setStatus('idle')
      })
      .catch((cause) => {
        if (!signal?.aborted) {
          setStatus('error')
          setError(cause instanceof Error ? cause.message : 'Le chargement du foyer a échoué.')
        }
      })
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    loadHousehold(controller.signal)
    return () => controller.abort()
  }, [loadHousehold])

  // Recharge l'état du foyer après une action, en affichant un message de succès.
  const reload = async (successMessage: string) => {
    const state = await getHousehold()
    setHousehold(state)
    setNotice(successMessage)
  }

  // Renvoie true si l'action a réussi, false sinon — les appelants ne réinitialisent
  // leur UI (champ, confirmation) que sur succès.
  const runAction = async (
    action: () => Promise<void>,
    successMessage: string,
  ): Promise<boolean> => {
    setBusy(true)
    setNotice(null)
    setError(null)
    try {
      await action()
      await reload(successMessage)
      return true
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'L\'action a échoué.')
      return false
    } finally {
      setBusy(false)
    }
  }

  const handleInvite = (event: React.FormEvent) => {
    event.preventDefault()
    const target = email.trim()
    if (target.length === 0) {
      return
    }
    void runAction(() => inviteToHousehold(target), `Invitation envoyée à ${target}.`).then(
      (succeeded) => {
        if (succeeded) {
          setEmail('')
        }
      },
    )
  }

  if (status === 'loading') {
    return (
      <>
        <h1>Mon foyer</h1>
        <p role="status">Chargement…</p>
      </>
    )
  }

  // Échec du chargement initial : aucune donnée à afficher, on propose de réessayer.
  if (household === null) {
    return (
      <>
        <h1>Mon foyer</h1>
        <p role="alert" className="app__error">
          {error ?? 'Le chargement du foyer a échoué.'}
        </p>
        <button type="button" onClick={() => loadHousehold()}>
          Réessayer
        </button>
      </>
    )
  }

  return (
    <>
      <h1>Mon foyer</h1>
      <p className="app__lead">
        Partage ton carnet de recettes avec les autres membres de ton foyer : vous voyez et modifiez
        la même base.
      </p>

      {notice !== null && (
        <p role="status" className="app__notice">
          {notice}
        </p>
      )}
      {error !== null && (
        <p role="alert" className="app__error">
          {error}
        </p>
      )}

      {household !== null && (
        <>
          <section aria-labelledby="household-members">
            <h2 id="household-members">Membres</h2>
            <ul>
              {household.members.map((member) => (
                <li key={member.userId}>
                  {label(member)}
                  {member.isMe && ' — moi'}
                </li>
              ))}
            </ul>
          </section>

          <section aria-labelledby="household-invite">
            <h2 id="household-invite">Inviter une personne</h2>
            <form onSubmit={handleInvite}>
              <label htmlFor="invite-email">Email de la personne à inviter</label>
              <input
                id="invite-email"
                type="email"
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                placeholder="prenom@exemple.fr"
                required
              />
              <button type="submit" disabled={busy}>
                Inviter
              </button>
            </form>
          </section>

          {household.incomingInvitations.length > 0 && (
            <section aria-labelledby="household-incoming">
              <h2 id="household-incoming">Invitations reçues</h2>
              <ul className="app__results">
                {household.incomingInvitations.map((invitation) => (
                  <li key={invitation.id} className="app__card">
                    <p>{label(invitation)} vous invite à rejoindre son foyer.</p>
                    {household.hasHousehold && (
                      <p className="app__notice">
                        Quittez d'abord votre foyer actuel pour accepter cette invitation.
                      </p>
                    )}
                    <div className="idea-card__actions">
                      <button
                        type="button"
                        disabled={busy || household.hasHousehold}
                        onClick={() =>
                          void runAction(
                            () => respondToInvitation(invitation.id, true),
                            'Vous avez rejoint le foyer.',
                          )
                        }
                      >
                        Accepter
                      </button>
                      <button
                        type="button"
                        disabled={busy}
                        onClick={() =>
                          void runAction(
                            () => respondToInvitation(invitation.id, false),
                            'Invitation refusée.',
                          )
                        }
                      >
                        Refuser
                      </button>
                    </div>
                  </li>
                ))}
              </ul>
            </section>
          )}

          {household.outgoingInvitations.length > 0 && (
            <section aria-labelledby="household-outgoing">
              <h2 id="household-outgoing">Invitations envoyées</h2>
              <ul className="app__results">
                {household.outgoingInvitations.map((invitation) => (
                  <li key={invitation.id} className="app__card">
                    <p>En attente : {label(invitation)}</p>
                    <div className="idea-card__actions">
                      <button
                        type="button"
                        disabled={busy}
                        onClick={() =>
                          void runAction(
                            () => cancelInvitation(invitation.id),
                            'Invitation annulée.',
                          )
                        }
                      >
                        Annuler
                      </button>
                    </div>
                  </li>
                ))}
              </ul>
            </section>
          )}

          {household.hasHousehold && (
            <section aria-labelledby="household-leave">
              <h2 id="household-leave">Quitter le foyer</h2>
              {confirmingLeave ? (
                <div className="idea-card__actions">
                  <span>Tes recettes redeviendront privées. Confirmer ?</span>
                  <button
                    type="button"
                    disabled={busy}
                    onClick={() =>
                      void runAction(() => leaveHousehold(), 'Vous avez quitté le foyer.').then(
                        (succeeded) => {
                          if (succeeded) {
                            setConfirmingLeave(false)
                          }
                        },
                      )
                    }
                  >
                    Oui, quitter
                  </button>
                  <button type="button" disabled={busy} onClick={() => setConfirmingLeave(false)}>
                    Annuler
                  </button>
                </div>
              ) : (
                <button type="button" disabled={busy} onClick={() => setConfirmingLeave(true)}>
                  Quitter le foyer
                </button>
              )}
            </section>
          )}
        </>
      )}
    </>
  )
}
