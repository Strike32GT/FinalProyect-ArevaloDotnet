import { useState } from 'react'
import { initialMuseums, initialReservations, initialSessions, initialTickets, initialUsers } from '../data/mock-data'
import type { AppUser, CartItem, Museum, Reservation, ReservationStatus, Ticket, VisitSession } from '../types'

const visitor = { name: 'Valeria Torres', email: 'valeria@ejemplo.pe' }

export function useRikuStore() {
  const [museums, setMuseums] = useState(initialMuseums)
  const [sessions, setSessions] = useState(initialSessions)
  const [cart, setCart] = useState<CartItem[]>([])
  const [reservations, setReservations] = useState(initialReservations)
  const [tickets, setTickets] = useState(initialTickets)
  const [users, setUsers] = useState(initialUsers)

  function addToCart(item: CartItem) {
    setCart((items) => {
      const existing = items.find((cartItem) => cartItem.sessionId === item.sessionId)
      return existing ? items.map((cartItem) => cartItem.sessionId === item.sessionId ? { ...cartItem, quantity: cartItem.quantity + item.quantity } : cartItem) : [...items, item]
    })
  }

  function updateCartQuantity(sessionId: string, quantity: number) {
    setCart((items) => quantity < 1 ? items.filter((item) => item.sessionId !== sessionId) : items.map((item) => item.sessionId === sessionId ? { ...item, quantity } : item))
  }

  function checkout() {
    const created = cart.map((item, index): Reservation => {
      const code = `RIKU-${Math.random().toString(36).slice(2, 6).toUpperCase()}`
      const reservation = { id: `res-${Date.now()}-${index}`, code, visitorName: visitor.name, visitorEmail: visitor.email, museumName: item.museumName, sessionId: item.sessionId, date: item.date, time: item.time, quantity: item.quantity, total: item.unitPrice * item.quantity, status: 'Confirmada' as const, createdAt: '2026-11-17' }
      const newTickets = Array.from({ length: item.quantity }, (_, ticketIndex): Ticket => ({ id: `tkt-${Date.now()}-${index}-${ticketIndex}`, code: `RK-${Math.random().toString(36).slice(2, 8).toUpperCase()}`, reservationCode: code, museumName: item.museumName, date: item.date, holder: visitor.name, status: 'Vigente' }))
      setTickets((current) => [...newTickets, ...current])
      setSessions((current) => current.map((session) => session.id === item.sessionId ? { ...session, available: Math.max(0, session.available - item.quantity) } : session))
      return reservation
    })
    setReservations((current) => [...created, ...current])
    setCart([])
    return created
  }

  const saveMuseum = (museum: Museum) => setMuseums((current) => current.some((item) => item.id === museum.id) ? current.map((item) => item.id === museum.id ? museum : item) : [...current, museum])
  const deleteMuseum = (id: string) => setMuseums((current) => current.filter((museum) => museum.id !== id))
  const saveSession = (session: VisitSession) => setSessions((current) => current.some((item) => item.id === session.id) ? current.map((item) => item.id === session.id ? session : item) : [...current, session])
  const deleteSession = (id: string) => setSessions((current) => current.filter((session) => session.id !== id))
  const updateReservationStatus = (id: string, status: ReservationStatus) => setReservations((current) => current.map((reservation) => reservation.id === id ? { ...reservation, status } : reservation))
  const deleteReservation = (id: string) => setReservations((current) => current.filter((reservation) => reservation.id !== id))
  const saveUser = (user: AppUser) => setUsers((current) => current.some((item) => item.id === user.id) ? current.map((item) => item.id === user.id ? user : item) : [...current, user])
  const deleteUser = (id: string) => setUsers((current) => current.filter((user) => user.id !== id))
  const validateTicket = (code: string) => {
    const target = tickets.find((ticket) => ticket.code.toLowerCase() === code.trim().toLowerCase())
    if (!target || target.status === 'Usado') return target
    const used = { ...target, status: 'Usado' as const }
    setTickets((current) => current.map((ticket) => ticket.id === target.id ? used : ticket))
    return used
  }

  return { museums, sessions, cart, reservations, tickets, users, visitor, addToCart, updateCartQuantity, checkout, saveMuseum, deleteMuseum, saveSession, deleteSession, updateReservationStatus, deleteReservation, saveUser, deleteUser, validateTicket }
}
