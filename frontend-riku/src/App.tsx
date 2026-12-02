import { startTransition, useEffect, useState, ViewTransition } from 'react'
import { BrowserRouter, Navigate, Route, Routes, useNavigate, useSearchParams } from 'react-router-dom'
import { AppShell } from './components/layout/AppShell'
import { Toast } from './components/ui/Toast'
import { AccountView } from './features/account/AccountView'
import { AdminView } from './features/administration/AdminView'
import { AuthView } from './features/auth/AuthView'
import { CatalogView } from './features/catalog/CatalogView'
import { NewsView } from './features/news/NewsView'
import { CartDrawer } from './features/reservations/CartDrawer'
import { CheckoutResultView, CheckoutView, ReservationsView, TicketsView } from './features/reservations/ReservationViews'
import { useRikuStore } from './hooks/useRikuStore'
import type { Role, TicketCategory } from './types'
import { getAccessToken } from './api/client'

function RoutedApp() {
  const store = useRikuStore()
  const { restoreSession, logout: clearSession } = store
  const navigate = useNavigate()
  const [role, setRole] = useState<Role | null>(null)
  const [sessionReady, setSessionReady] = useState(() => !getAccessToken())
  const [cartOpen, setCartOpen] = useState(false)
  const [toast, setToast] = useState<string | null>(null)
  const cartCount = store.cart.reduce((sum, item) => sum + item.quantity, 0)
  const go = (path: string) => startTransition(() => navigate(path))
  const notify = (message: string) => setToast(message)
  useEffect(() => { if (!toast) return undefined; const timer = window.setTimeout(() => setToast(null), 3600); return () => window.clearTimeout(timer) }, [toast])
  useEffect(() => { if (!getAccessToken()) return; let active = true; void restoreSession().then((restoredRole) => { if (active) setRole(restoredRole) }).catch(() => { if (active) { clearSession(); setRole(null) } }).finally(() => { if (active) setSessionReady(true) }); return () => { active = false } }, [restoreSession, clearSession])
  const addToCart = (session: typeof store.sessions[number], museum: typeof store.museums[number], quantity: number, ticketCategory: TicketCategory, ticketTypeId?: string) => {
    const cartKind = store.cart[0]?.museumKind
    if (cartKind && cartKind !== museum.kind) {
      notify(`Tu carrito ya contiene museos ${cartKind.toLowerCase()}es. Finaliza o vacíalo antes de combinar tipos de museo.`)
      return
    }
    const price = session.ticketTypes?.find((item) => item.name === ticketCategory)?.price
    const unitPrice = museum.kind === 'Nacional' ? 0 : price ?? session.price
    store.addToCart({ key: `${session.id}-${ticketCategory}`, sessionId: session.id, museumId: museum.id, museumName: museum.name, museumKind: museum.kind, date: session.date, time: session.time, quantity, unitPrice, ticketCategory, ticketTypeId })
    notify(`${quantity} entrada(s) ${ticketCategory.toLowerCase()} agregada(s) al carrito.`)
  }
  const onAuthenticate = async (data: { email: string; password: string; firstName?: string; lastName?: string }) => { const nextRole = await store.signIn(window.location.pathname === '/registro' ? 'register' : 'login', data); setRole(nextRole); return nextRole }
  const onGoogleAuthenticate = async (credential: string) => { const nextRole = await store.signInWithGoogle(credential); setRole(nextRole); return nextRole }
  const logout = () => { setToast(null); store.logout(); setRole(null); setCartOpen(false); go('/login') }
  const privatePage = (element: React.ReactNode) => !sessionReady ? <SessionLoading /> : store.profile ? shell(element) : <Navigate replace to="/login" />
  const shell = (element: React.ReactNode) => <AppShell cartCount={cartCount} isAdmin={role === 'Administrador'} profileAvatarUrl={store.profile?.avatarUrl} profileName={store.profile?.fullName} onLogout={logout} onOpenCart={() => setCartOpen(true)}><PageTransition>{element}</PageTransition><CartDrawer cart={store.cart} isOpen={cartOpen} onCheckout={() => { setCartOpen(false); go('/checkout') }} onClose={() => setCartOpen(false)} onUpdate={store.updateCartQuantity} /><Toast message={store.profile ? toast : null} onClose={() => setToast(null)} /></AppShell>
  return <Routes>
    <Route element={!sessionReady ? <SessionLoading /> : store.profile ? <Navigate replace to={role === 'Administrador' ? '/admin' : '/inicio'} /> : <Navigate replace to="/login" />} path="/" />
    <Route element={<AuthView key="login" mode="login" onAccess={onAuthenticate} onGoogleAccess={onGoogleAuthenticate} />} path="/login" />
    <Route element={<AuthView key="register" mode="register" onAccess={onAuthenticate} onGoogleAccess={onGoogleAuthenticate} />} path="/registro" />
    <Route element={privatePage(<CatalogView museums={store.museums} onAdd={addToCart} onOpenCart={() => setCartOpen(true)} sessions={store.sessions} showHero />)} path="/inicio" />
    <Route element={privatePage(<CatalogView museums={store.museums} onAdd={addToCart} onOpenCart={() => setCartOpen(true)} sessions={store.sessions} />)} path="/museos" />
    <Route element={privatePage(<NewsView news={store.news.filter((article) => article.isPublished && new Date(article.publishedAt) <= new Date())} />)} path="/noticias" />
    <Route element={<Navigate replace to="/inicio" />} path="/carrito" />
    <Route element={privatePage(<CheckoutView cart={store.cart} onBack={() => { setCartOpen(true); go('/inicio') }} onCreate={store.createCheckoutReservations} onFreeConfirmed={() => { notify('¡Reservas confirmadas! Tus entradas digitales ya están disponibles.'); go('/reservas') }} onGetMethods={store.getPaymentMethods} onStripe={store.beginStripeCheckout} onYape={store.settleYapeBatch} />)} path="/checkout" />
    <Route element={privatePage(<CheckoutResultRoute onLoad={store.getReservation} onRetryStripe={store.beginStripeCheckout} onReservations={() => go('/reservas')} />)} path="/checkout/resultado" />
    <Route element={privatePage(<ReservationsView onTickets={() => go('/entradas')} reservations={store.reservations} />)} path="/reservas" />
    <Route element={privatePage(<TicketsView tickets={store.tickets} />)} path="/entradas" />
    <Route element={privatePage(<AccountView profile={store.profile} onSave={store.updateProfile} onReservations={() => go('/reservas')} onTickets={() => go('/entradas')} />)} path="/cuenta" />
    <Route element={<Navigate replace to="/admin/reservas" />} path="/admin/entradas" />
    <Route element={!sessionReady ? <SessionLoading /> : store.profile && role === 'Administrador' ? shell(<AdminView {...store} notify={notify} />) : <Navigate replace to={store.profile ? '/inicio' : '/login'} />} path="/admin/*" />
    <Route element={<Navigate replace to="/login" />} path="*" />
  </Routes>
}

function CheckoutResultRoute({ onLoad, onRetryStripe, onReservations }: { onLoad: (id: string) => Promise<{ id: string; code: string; status: string; totalAmount: number }>; onRetryStripe: (id: string) => Promise<{ checkoutUrl: string }>; onReservations: () => void }) { const [params] = useSearchParams(); return <CheckoutResultView onLoad={onLoad} onReservations={onReservations} onRetryStripe={onRetryStripe} reservationId={params.get('reservation')} /> }

function PageTransition({ children }: { children: React.ReactNode }) { return <ViewTransition default="none" enter="fade-in" exit="fade-out"><div>{children}</div></ViewTransition> }
function SessionLoading() { return <main aria-live="polite" className="grid min-h-[100dvh] place-items-center bg-stone-50 text-sm font-semibold text-emerald-950">Verificando sesión…</main> }
function App() { return <BrowserRouter><RoutedApp /></BrowserRouter> }
export default App
