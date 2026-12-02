import { apiRequest, jsonBody, setAccessToken } from './client'

type Page<T> = { items: T[]; page: number; pageSize: number; totalCount: number; totalPages: number }
type AuthUser = { id: string; email: string; firstName: string; lastName: string; fullName: string; roles: string[]; isActive: boolean; avatarUrl: string | null; createdAt: string }
type AuthResponse = { accessToken: string; user: AuthUser }
type MuseumDto = { id: string; name: string; slug: string; museumType: 'National' | 'Private'; description: string; address: string; district: string; city: string; coverImageUrl: string | null; isActive: boolean; createdAt: string }
type MuseumDetailDto = MuseumDto & { address: string; images: { id: string; url: string; altText: string; isCover: boolean }[] }
type SessionDto = { id: string; museumId: string; visitDate: string; startsAt: string; endsAt: string; capacity: number; availableCapacity: number; prices: { ticketTypeId: string; ticketTypeName: string; amount: number; currency: string }[] }
type TicketTypeDto = { id: string; name: string; currentPrice: { amount: number } | null }
type AdminTicketTypeDto = { id: string; museumId: string; name: string; description: string; minAge: number | null; maxAge: number | null; isActive: boolean; currentPrice: { id: string; amount: number; currency: string; validFrom: string; validTo: string | null; isActive: boolean } | null; prices: { id: string; amount: number; currency: string; validFrom: string; validTo: string | null; isActive: boolean }[] | null }
type ReservationDto = { id: string; code: string; status: 'Pending' | 'Confirmed' | 'Cancelled' | 'Expired'; museumId: string; museumName: string; visitSessionId: string; visitDate: string; startsAt: string; totalQuantity: number; totalAmount: number; createdAt: string; visitor: { fullName: string; email: string }; items: { ticketTypeName: string; quantity: number }[] }
export type PaymentMethodsDto = { stripeAvailable: boolean; yapeAvailable: boolean }
export type StripeCheckoutDto = { reservationId: string; checkoutUrl: string; expiresAt: string }
type TicketDto = { id: string; code: string; status: 'Valid' | 'Used' | 'Cancelled' | 'Expired'; reservationCode: string; museumName: string; visitDate: string; ticketTypeName: string; holderName: string }
export type AnalyticsPeriod = { days: number; from: string; to: string; previousFrom: string; previousTo: string }
export type AnalyticsMetric = { current: number; previous: number; changePercentage: number | null; format: 'number' | 'currency' | 'percent' }
export type AnalyticsPoint = { label: string; value: number; secondaryValue: number | null }
export type AnalyticsChart = { key: string; title: string; kind: 'bar' | 'line' | 'doughnut'; points: AnalyticsPoint[] }
export type AnalyticsResponse = { scope: AnalyticsScope; period: AnalyticsPeriod; metrics: Record<string, AnalyticsMetric>; charts: AnalyticsChart[] }
export type AnalyticsScope = 'museums' | 'sessions' | 'prices' | 'reservations' | 'users'
export type DashboardAnalytics = { period: AnalyticsPeriod; modules: { scope: AnalyticsScope; title: string; path: string; primary: AnalyticsMetric; secondary: AnalyticsMetric }[]; charts?: AnalyticsChart[] }
export type NewsArticle = { id: string; title: string; summary: string; imageUrl: string; publishedAt: string; isPublished: boolean; createdAt: string; updatedAt: string }

export type ApiMuseum = MuseumDto
export type ApiMuseumDetail = MuseumDetailDto
export type ApiSession = SessionDto
export type ApiTicketType = TicketTypeDto
export type ApiReservation = ReservationDto
export type ApiTicket = TicketDto

export async function authenticate(mode: 'login' | 'register', data: { email: string; password: string; firstName?: string; lastName?: string }) {
  const response = await apiRequest<AuthResponse>(`/auth/${mode}`, {
    method: 'POST', body: jsonBody(mode === 'login' ? data : { ...data, firstName: data.firstName, lastName: data.lastName }),
  })
  setAccessToken(response.accessToken)
  return response.user
}

export async function getGoogleConfiguration() {
  return apiRequest<{ clientId: string }>('/auth/google/config')
}

export async function authenticateWithGoogle(credential: string) {
  const response = await apiRequest<AuthResponse>('/auth/google', { method: 'POST', body: jsonBody({ credential }) })
  setAccessToken(response.accessToken)
  return response.user
}

export async function fetchMuseums(admin = false) {
  const page = await apiRequest<Page<MuseumDto>>(`${admin ? '/admin/museums' : '/museums'}?page=1&pageSize=100`)
  return page.items
}
export function fetchMuseumDetail(idOrSlug: string, admin = false) {
  return apiRequest<MuseumDetailDto>(`/${admin ? 'admin/' : ''}museums/${idOrSlug}`)
}
export async function fetchNews(admin = false) { return (await apiRequest<Page<NewsArticle>>(`${admin ? '/admin/news' : '/news'}?page=1&pageSize=100`)).items }
export function saveNewsArticle(id: string | null, data: Omit<NewsArticle, 'id' | 'createdAt' | 'updatedAt'>) {
  return apiRequest<NewsArticle>(id ? `/admin/news/${id}` : '/admin/news', { method: id ? 'PUT' : 'POST', body: jsonBody(data) })
}
export function deleteNewsArticle(id: string) { return apiRequest<void>(`/admin/news/${id}`, { method: 'DELETE' }) }

export async function fetchSessions(museumId: string, admin = false) {
  const path = admin ? `/admin/sessions?museumId=${museumId}&page=1&pageSize=100` : `/museums/${museumId}/sessions?page=1&pageSize=100&onlyAvailable=true`
  return (await apiRequest<Page<SessionDto>>(path)).items
}

export function fetchTicketTypes(museumId: string) {
  return apiRequest<TicketTypeDto[]>(`/museums/${museumId}/ticket-types`)
}

export function fetchMyProfile() { return apiRequest<AuthUser>('/me') }
export function updateMyProfile(data: { firstName: string; lastName: string; email: string }) {
  return apiRequest<AuthUser>('/me', { method: 'PUT', body: jsonBody(data) })
}

export async function fetchMyReservations() { return (await apiRequest<Page<ReservationDto>>('/reservations/mine?page=1&pageSize=100')).items }
export function fetchReservation(id: string) { return apiRequest<ReservationDto>(`/reservations/${id}`) }
export function fetchPaymentMethods() { return apiRequest<PaymentMethodsDto>('/reservations/payment-methods') }
export async function fetchMyTickets() { return (await apiRequest<Page<TicketDto>>('/tickets/mine?page=1&pageSize=100')).items }

export function createReservation(visitSessionId: string, items: { ticketTypeId: string; quantity: number }[]) {
  return apiRequest<ReservationDto>('/reservations', { method: 'POST', body: jsonBody({ visitSessionId, items }) })
}

export function payReservation(id: string, method: 'Yape', simulateRejection = false) {
  return apiRequest<ReservationDto>(`/reservations/${id}/payments`, { method: 'POST', body: jsonBody({ method, simulateRejection }) })
}
export function createStripeCheckout(id: string) { return apiRequest<StripeCheckoutDto>(`/reservations/${id}/stripe-checkout`, { method: 'POST' }) }

export function fetchAdminReservations() { return apiRequest<Page<ReservationDto>>('/admin/reservations?page=1&pageSize=100').then((page) => page.items) }
export function fetchAdminUsers() { return apiRequest<Page<AuthUser>>('/admin/users?page=1&pageSize=100').then((page) => page.items) }
export function fetchAdminTickets() { return apiRequest<Page<TicketDto>>('/admin/tickets?page=1&pageSize=100').then((page) => page.items) }
export function fetchAdminDashboard(days: 7 | 30 | 90) { return apiRequest<DashboardAnalytics>(`/admin/dashboard?days=${days}`) }
export function fetchAdminAnalytics(scope: AnalyticsScope, days: 7 | 30 | 90) { return apiRequest<AnalyticsResponse>(`/admin/analytics/${scope}?days=${days}`) }
export function fetchAdminTicketTypes(museumId: string) { return apiRequest<AdminTicketTypeDto[]>(`/admin/museums/${museumId}/ticket-types`) }
export function createAdminTicketType(museumId: string, data: { name: string; description: string; minAge: number | null; maxAge: number | null; price: number; validFrom: string }) {
  return apiRequest<AdminTicketTypeDto>(`/admin/museums/${museumId}/ticket-types`, { method: 'POST', body: jsonBody({ name: data.name, description: data.description, minAge: data.minAge, maxAge: data.maxAge, initialPrice: data.price, currency: 'PEN', priceValidFrom: data.validFrom }) })
}
export function updateAdminTicketType(id: string, data: { name: string; description: string; minAge: number | null; maxAge: number | null; active: boolean }) {
  return apiRequest<AdminTicketTypeDto>(`/admin/ticket-types/${id}`, { method: 'PUT', body: jsonBody({ name: data.name, description: data.description, minAge: data.minAge, maxAge: data.maxAge, isActive: data.active }) })
}
export function addAdminTicketPrice(id: string, amount: number, validFrom: string) {
  return apiRequest<AdminTicketTypeDto>(`/admin/ticket-types/${id}/prices`, { method: 'POST', body: jsonBody({ amount, currency: 'PEN', validFrom }) })
}
export function deactivateAdminTicketPrice(id: string, priceId: string) { return apiRequest<void>(`/admin/ticket-types/${id}/prices/${priceId}`, { method: 'DELETE' }) }
export function saveAdminUser(id: string, user: { firstName: string; lastName: string; email: string; role: 'Visitor' | 'Administrator'; isActive: boolean; password?: string }) {
  const body = { firstName: user.firstName, lastName: user.lastName, email: user.email, role: user.role, isActive: user.isActive }
  return /^[0-9a-f-]{36}$/i.test(id)
    ? apiRequest<AuthUser>(`/admin/users/${id}`, { method: 'PUT', body: jsonBody(body) })
    : apiRequest<AuthUser>('/admin/users', { method: 'POST', body: jsonBody({ ...body, password: user.password }) })
}
export function deactivateUser(id: string) { return apiRequest<void>(`/admin/users/${id}`, { method: 'DELETE' }) }

export function validateTicket(code: string) {
  return apiRequest<{ accepted: boolean; message: string; ticket?: TicketDto }>('/admin/tickets/validate', { method: 'POST', body: jsonBody({ code }) })
}

export async function upsertMuseum(id: string, data: { name: string; kind: 'Nacional' | 'Privado'; district: string; address?: string; city?: string; description: string; image: string; active: boolean }) {
  const body = { name: data.name, slug: data.name.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, ''), museumType: data.kind === 'Nacional' ? 'National' : 'Private', description: data.description, address: data.address?.trim() || data.district, district: data.district, city: data.city?.trim() || 'Lima', isActive: data.active }
  const isUpdate = /^[0-9a-f-]{36}$/i.test(id)
  const museum = isUpdate
    ? await apiRequest<MuseumDto>(`/admin/museums/${id}`, { method: 'PUT', body: jsonBody(body) })
    : await apiRequest<MuseumDto>('/admin/museums', { method: 'POST', body: jsonBody(body) })
  if (isUpdate) {
    const existing = await fetchMuseumDetail(museum.id, true)
    await Promise.all(existing.images.map((image) => apiRequest<void>(`/admin/museums/${museum.id}/images/${image.id}`, { method: 'DELETE' })))
  }
  if (data.image) await apiRequest(`/admin/museums/${museum.id}/images`, { method: 'POST', body: jsonBody({ url: data.image, altText: data.name, isCover: true }) })
  return museum
}

export function deactivateMuseum(id: string) { return apiRequest<void>(`/admin/museums/${id}`, { method: 'DELETE' }) }

export function upsertSession(id: string, data: { museumId: string; date: string; time: string; capacity: number }) {
  const body = { visitDate: data.date, startsAt: data.time, endsAt: `${String((Number(data.time.slice(0, 2)) + 2) % 24).padStart(2, '0')}:${data.time.slice(3, 5)}`, capacity: data.capacity, status: 'Open' }
  return id.includes('-') && /^[0-9a-f-]{36}$/i.test(id)
    ? apiRequest<SessionDto>(`/admin/sessions/${id}`, { method: 'PUT', body: jsonBody(body) })
    : apiRequest<SessionDto>('/admin/sessions', { method: 'POST', body: jsonBody({ ...body, museumId: data.museumId }) })
}

export function deleteSession(id: string) { return apiRequest<void>(`/admin/sessions/${id}`, { method: 'DELETE' }) }
export function confirmReservation(id: string) { return apiRequest<ReservationDto>(`/admin/reservations/${id}/confirm`, { method: 'POST' }) }
export function cancelReservation(id: string) { return apiRequest<ReservationDto>(`/admin/reservations/${id}/cancel`, { method: 'POST' }) }
