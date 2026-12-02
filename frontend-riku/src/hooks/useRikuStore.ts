import { useCallback, useEffect, useState } from 'react'
import {
  addAdminTicketPrice, authenticate, authenticateWithGoogle, cancelReservation, confirmReservation, createAdminTicketType, createReservation, createStripeCheckout, deactivateAdminTicketPrice, deactivateMuseum, deactivateUser,
  deleteSession as deleteApiSession, deleteNewsArticle, fetchAdminReservations, fetchAdminTickets, fetchAdminUsers,
  fetchAdminTicketTypes, fetchMuseumDetail, fetchMuseums, fetchMyProfile, fetchMyReservations, fetchMyTickets, fetchPaymentMethods, fetchReservation, fetchSessions, payReservation,
  saveAdminUser, saveNewsArticle, updateAdminTicketType, updateMyProfile, upsertMuseum, upsertSession, validateTicket as validateApiTicket, fetchNews,
} from '../api/riku-api'
import { setAccessToken } from '../api/client'
import type { ApiMuseumDetail, ApiReservation, NewsArticle } from '../api/riku-api'
import type { AppUser, CartItem, Museum, MuseumTicketType, Reservation, ReservationStatus, Ticket, TicketCategory, TicketPrice, VisitSession } from '../types'

type ApiUser = { id: string; email: string; firstName: string; lastName: string; fullName: string; roles: string[]; isActive: boolean; avatarUrl: string | null; createdAt: string }
const asUser = (user: ApiUser): AppUser => ({ id: user.id, name: user.fullName, email: user.email, role: user.roles.includes('Administrator') ? 'Administrador' : 'Visitante', active: user.isActive, joinedAt: user.createdAt.slice(0, 10) })
const asMuseum = (item: Awaited<ReturnType<typeof fetchMuseums>>[number], detail?: ApiMuseumDetail): Museum => ({ id: item.id, name: item.name, kind: item.museumType === 'National' ? 'Nacional' : 'Privado', district: item.district, address: detail?.address ?? item.address, city: detail?.city ?? item.city, description: item.description, image: detail?.images.find((image) => image.isCover)?.url ?? item.coverImageUrl ?? 'https://images.unsplash.com/photo-1564399579883-451a5d44ec08?auto=format&fit=crop&w=1200&q=85', active: item.isActive })
const categoryOf = (name: string): TicketCategory => /niñ|child/i.test(name) ? 'Niño' : /mayor|senior/i.test(name) ? 'Adulto mayor' : 'Adulto'
const statusOf = (status: string): ReservationStatus => status === 'Confirmed' ? 'Confirmada' : status === 'Cancelled' || status === 'Expired' ? 'Cancelada' : 'Pendiente'
const asReservation = (item: Awaited<ReturnType<typeof fetchMyReservations>>[number]): Reservation => ({ id: item.id, code: item.code, visitorName: item.visitor.fullName, visitorEmail: item.visitor.email, museumName: item.museumName, sessionId: item.visitSessionId, date: item.visitDate, time: item.startsAt.slice(0, 5), quantity: item.totalQuantity, total: item.totalAmount, status: statusOf(item.status), createdAt: item.createdAt.slice(0, 10) })
const asTicket = (item: Awaited<ReturnType<typeof fetchMyTickets>>[number]): Ticket => ({ id: item.id, code: item.code, reservationCode: item.reservationCode, museumName: item.museumName, date: item.visitDate, holder: item.holderName, category: categoryOf(item.ticketTypeName), status: item.status === 'Valid' ? 'Vigente' : 'Usado' })
const asTicketType = (item: Awaited<ReturnType<typeof fetchAdminTicketTypes>>[number]): MuseumTicketType => {
  const price = (value: NonNullable<typeof item.currentPrice>): TicketPrice => ({ id: value.id, amount: value.amount, currency: value.currency, validFrom: value.validFrom, validTo: value.validTo, active: value.isActive })
  return { id: item.id, museumId: item.museumId, name: item.name, description: item.description, minAge: item.minAge, maxAge: item.maxAge, active: item.isActive, currentPrice: item.currentPrice ? price(item.currentPrice) : null, prices: item.prices?.map(price) ?? [] }
}

export function useRikuStore() {
  const [museums, setMuseums] = useState<Museum[]>([])
  const [sessions, setSessions] = useState<VisitSession[]>([])
  const [cart, setCart] = useState<CartItem[]>([])
  const [reservations, setReservations] = useState<Reservation[]>([])
  const [tickets, setTickets] = useState<Ticket[]>([])
  const [users, setUsers] = useState<AppUser[]>([])
  const [ticketTypes, setTicketTypes] = useState<MuseumTicketType[]>([])
  const [profile, setProfile] = useState<ApiUser | null>(null)
  const [news, setNews] = useState<NewsArticle[]>([])

  const loadPublicCatalog = useCallback(async () => {
    const rows = await fetchMuseums()
    const details = await Promise.all(rows.map((museum) => fetchMuseumDetail(museum.id)))
    const catalog = rows.map((museum, index) => asMuseum(museum, details[index]))
    const schedules = (await Promise.all(catalog.map(async (museum) => {
      const rows = await fetchSessions(museum.id)
      return rows.map((row): VisitSession => ({
        id: row.id, museumId: row.museumId, date: row.visitDate, time: row.startsAt.slice(0, 5), capacity: row.capacity,
        available: row.availableCapacity, price: row.prices[0]?.amount ?? 0,
        ticketTypes: row.prices.map((price) => ({ id: price.ticketTypeId, name: categoryOf(price.ticketTypeName), price: price.amount })),
      }))
    }))).flat()
    setMuseums(catalog)
    setSessions(schedules)
  }, [])

  const loadVisitorData = useCallback(async () => {
    const [account, bookings, admissions] = await Promise.all([fetchMyProfile(), fetchMyReservations(), fetchMyTickets()])
    setProfile(account)
    setReservations(bookings.map(asReservation))
    setTickets(admissions.map(asTicket))
    return account
  }, [])

  const loadAdminData = useCallback(async () => {
    const [museumRows, userRows, bookingRows, ticketRows, newsRows] = await Promise.all([fetchMuseums(true), fetchAdminUsers(), fetchAdminReservations(), fetchAdminTickets(), fetchNews(true)])
    const museumDetails = await Promise.all(museumRows.map((museum) => fetchMuseumDetail(museum.id, true)))
    const [scheduleGroups, ticketTypeGroups] = await Promise.all([
      Promise.all(museumRows.map((museum) => fetchSessions(museum.id, true))),
      Promise.all(museumRows.map((museum) => fetchAdminTicketTypes(museum.id))),
    ])
    const scheduleRows = scheduleGroups.flat()
    const ticketTypeRows = ticketTypeGroups.flat()
    setMuseums(museumRows.map((museum, index) => asMuseum(museum, museumDetails[index])))
    setSessions(scheduleRows.map((row): VisitSession => ({ id: row.id, museumId: row.museumId, date: row.visitDate, time: row.startsAt.slice(0, 5), capacity: row.capacity, available: row.availableCapacity, price: row.prices[0]?.amount ?? 0, ticketTypes: row.prices.map((price) => ({ id: price.ticketTypeId, name: categoryOf(price.ticketTypeName), price: price.amount })) })))
    setUsers(userRows.map(asUser))
    setTicketTypes(ticketTypeRows.map(asTicketType))
    setReservations(bookingRows.map(asReservation))
    setTickets(ticketRows.map(asTicket))
    setNews(newsRows)
  }, [])

  useEffect(() => { void Promise.resolve().then(loadPublicCatalog).catch((error: unknown) => console.error('Riku API catalog:', error)) }, [loadPublicCatalog])
  useEffect(() => { void fetchNews().then(setNews).catch((error: unknown) => console.error('Riku API news:', error)) }, [])

  async function signIn(mode: 'login' | 'register', data: { email: string; password: string; firstName?: string; lastName?: string }) {
    const account = await authenticate(mode, data)
    setProfile(account)
    if (account.roles.includes('Administrator')) await loadAdminData()
    else await loadVisitorData()
    return asUser(account).role
  }

  async function signInWithGoogle(credential: string) {
    const account = await authenticateWithGoogle(credential)
    setProfile(account)
    if (account.roles.includes('Administrator')) await loadAdminData()
    else await loadVisitorData()
    return asUser(account).role
  }

  const restoreSession = useCallback(async () => {
    const account = await fetchMyProfile()
    setProfile(account)
    if (account.roles.includes('Administrator')) await loadAdminData()
    else await loadVisitorData()
    return asUser(account).role
  }, [loadAdminData, loadVisitorData])

  function addToCart(item: CartItem) {
    setCart((items) => { const existing = items.find((cartItem) => cartItem.key === item.key); return existing ? items.map((cartItem) => cartItem.key === item.key ? { ...cartItem, quantity: cartItem.quantity + item.quantity } : cartItem) : [...items, item] })
  }
  function updateCartQuantity(key: string, quantity: number) {
    setCart((items) => quantity < 1 ? items.filter((item) => item.key !== key) : items.map((item) => item.key === key ? { ...item, quantity } : item))
  }

  async function createCheckoutReservations(): Promise<ApiReservation[]> {
    const groups = cart.reduce((result, item) => {
      const lines = result.get(item.sessionId) ?? []
      lines.push(item)
      result.set(item.sessionId, lines)
      return result
    }, new Map<string, CartItem[]>())
    try {
      const reservations: ApiReservation[] = []
      for (const [sessionId, lines] of groups) {
        if (lines.some((item) => !item.ticketTypeId)) throw new Error('Vuelve a elegir el tipo de entrada para actualizar su precio.')
        reservations.push(await createReservation(sessionId, lines.flatMap((item) => item.ticketTypeId ? [{ ticketTypeId: item.ticketTypeId, quantity: item.quantity }] : [])))
      }
      if (reservations.every((reservation) => reservation.totalAmount === 0)) setCart([])
      await Promise.all([loadVisitorData(), loadPublicCatalog()]).catch((error: unknown) => console.error('Riku API refresh after reservation:', error))
      return reservations
    } catch (error) {
      await loadPublicCatalog().catch((refreshError: unknown) => console.error('Riku API refresh after unavailable capacity:', refreshError))
      throw error
    }
  }

  async function settleYapeBatch(reservationIds: string[], simulateRejection: boolean) {
    const reservations: ApiReservation[] = []
    for (const reservationId of reservationIds) reservations.push(await payReservation(reservationId, 'Yape', simulateRejection))
    if (reservations.every((reservation) => reservation.status === 'Confirmed')) setCart([])
    await Promise.all([loadVisitorData(), loadPublicCatalog()]).catch((error: unknown) => console.error('Riku API refresh after Yape:', error))
    return reservations
  }

  function beginStripeCheckout(reservationId: string) { return createStripeCheckout(reservationId) }

  async function saveMuseum(museum: Museum) {
    await upsertMuseum(museum.id, museum)
    await Promise.all([loadPublicCatalog(), loadAdminData()])
  }
  async function removeMuseum(id: string) { await deactivateMuseum(id); await Promise.all([loadPublicCatalog(), loadAdminData()]) }
  async function saveSession(session: VisitSession) {
    await upsertSession(session.id, session)
    await loadAdminData()
  }
  async function removeSession(id: string) { await deleteApiSession(id); await loadAdminData() }
  async function changeReservationStatus(id: string, status: ReservationStatus) {
    if (status === 'Confirmada') await confirmReservation(id)
    else if (status === 'Cancelada') await cancelReservation(id)
    else throw new Error('El estado pendiente lo administra el flujo de pago.')
    await loadAdminData()
  }
  async function removeReservation(id: string) { await cancelReservation(id); await loadAdminData() }
  async function saveUser(user: AppUser, password?: string) {
    const parts = user.name.trim().split(/\s+/)
    await saveAdminUser(user.id, { firstName: parts[0] ?? '', lastName: parts.slice(1).join(' '), email: user.email, role: user.role === 'Administrador' ? 'Administrator' : 'Visitor', isActive: user.active, ...(password ? { password } : {}) })
    await loadAdminData()
  }
  async function saveTicketType(data: { id: string; museumId: string; name: string; description: string; minAge: number | null; maxAge: number | null; active: boolean; price: number; validFrom: string }) {
    if (/^[0-9a-f-]{36}$/i.test(data.id)) {
      await updateAdminTicketType(data.id, data)
      const currentPrice = ticketTypes.find((type) => type.id === data.id)?.currentPrice
      if (data.price !== (currentPrice?.amount ?? 0)) await addAdminTicketPrice(data.id, data.price, data.validFrom)
    } else {
      await createAdminTicketType(data.museumId, data)
    }
    await loadAdminData()
  }
  async function removeTicketPrice(ticketTypeId: string, priceId: string) { await deactivateAdminTicketPrice(ticketTypeId, priceId); await loadAdminData() }
  async function removeUser(id: string) { await deactivateUser(id); await loadAdminData() }
  async function saveNews(data: Omit<NewsArticle, 'id' | 'createdAt' | 'updatedAt'>, id?: string) {
    await saveNewsArticle(id ?? null, data)
    const [adminNews, publicNews] = await Promise.all([fetchNews(true), fetchNews()])
    setNews(adminNews.length ? adminNews : publicNews)
  }
  async function removeNews(id: string) { await deleteNewsArticle(id); setNews(await fetchNews(true)) }
  async function validateTicket(code: string) {
    const response = await validateApiTicket(code)
    await loadAdminData()
    return { accepted: response.accepted, message: response.message, ticket: response.ticket ? asTicket(response.ticket) : undefined }
  }
  async function updateProfile(data: { firstName: string; lastName: string; email: string }) { const account = await updateMyProfile(data); setProfile(account); return account }
  const logout = useCallback(() => { setAccessToken(null); setProfile(null); setReservations([]); setTickets([]); setUsers([]); setCart([]) }, [])

  return { museums, sessions, cart, reservations, tickets, users, ticketTypes, news, profile, visitor: profile ? asUser(profile) : null, addToCart, updateCartQuantity, createCheckoutReservations, settleYapeBatch, beginStripeCheckout, getPaymentMethods: fetchPaymentMethods, getReservation: fetchReservation, signIn, signInWithGoogle, restoreSession, logout, loadVisitorData, updateProfile, saveMuseum, deleteMuseum: removeMuseum, saveSession, deleteSession: removeSession, updateReservationStatus: changeReservationStatus, deleteReservation: removeReservation, saveUser, deleteUser: removeUser, saveTicketType, deleteTicketPrice: removeTicketPrice, saveNews, deleteNews: removeNews, validateTicket }
}
