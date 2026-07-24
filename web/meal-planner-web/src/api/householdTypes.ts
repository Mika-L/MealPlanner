export interface HouseholdMember {
  userId: string
  email: string
  displayName: string | null
  isMe: boolean
}

export interface HouseholdInvitation {
  id: string
  email: string
  displayName: string | null
}

export interface HouseholdState {
  hasHousehold: boolean
  members: HouseholdMember[]
  incomingInvitations: HouseholdInvitation[]
  outgoingInvitations: HouseholdInvitation[]
}
