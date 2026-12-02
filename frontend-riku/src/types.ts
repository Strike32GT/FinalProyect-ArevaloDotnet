export type Role = 'Visitante' | 'Administrador'
export type MuseumKind = 'Nacional' | 'Privado'
export type ReservationStatus = 'Pendiente' | 'Confirmada' | 'Cancelada'
export type TicketStatus = 'Vigente' | 'Usado'
export type TicketCategory = 'Adulto' | 'Niño' | 'Adulto mayor'

export type Museum = {
  id: string
  name: string
  kind: MuseumKind
  district: string
  address?: string
  city?: string
  description: string
  image: string
  active: boolean
}

export type VisitSession = {
  id: string
  museumId: string
  date: string
  time: string
  capacity: number
  available: number
  price: number
  ticketTypes?: { id: string; name: TicketCategory; price: number }[]
}

export type CartItem = {
  key: string
  sessionId: string
  museumId: string
  museumName: string
  museumKind: MuseumKind
  date: string
  time: string
  quantity: number
  unitPrice: number
  ticketCategory: TicketCategory
  ticketTypeId?: string
}

export type Reservation = {
  id: string
  code: string
  visitorName: string
  visitorEmail: string
  museumName: string
  sessionId: string
  date: string
  time: string
  quantity: number
  total: number
  status: ReservationStatus
  createdAt: string
}

export type Ticket = {
  id: string
  code: string
  reservationCode: string
  museumName: string
  date: string
  holder: string
  category: TicketCategory
  status: TicketStatus
}

export type TicketPrice = { id: string; amount: number; currency: string; validFrom: string; validTo: string | null; active: boolean }

export type MuseumTicketType = {
  id: string
  museumId: string
  name: string
  description: string
  minAge: number | null
  maxAge: number | null
  active: boolean
  currentPrice: TicketPrice | null
  prices: TicketPrice[]
}

export type AppUser = {
  id: string
  name: string
  email: string
  role: Role
  active: boolean
  joinedAt: string
}
