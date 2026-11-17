import { startTransition, useEffect, useState, ViewTransition } from 'react'
import { BrowserRouter, Navigate, Route, Routes, useNavigate } from 'react-router-dom'
import { AppShell } from './components/layout/AppShell'
import { Toast } from './components/ui/Toast'
import { AccountView } from './features/account/AccountView'
import { AdminView } from './features/administration/AdminView'
import { AuthView } from './features/auth/AuthView'
import { CatalogView } from './features/catalog/CatalogView'
import { NewsView } from './features/news/NewsView'
import { CartDrawer } from './features/reservations/CartDrawer'
import { CheckoutView, ReservationsView, TicketsView } from './features/reservations/ReservationViews'
import { useRikuStore } from './hooks/useRikuStore'
import type { Role, TicketCategory } from './types'

function RoutedApp() {
  const store = useRikuStore()
  const navigate = useNavigate()
  const [role, setRole] = useState<Role>('Visitante')
  const [cartOpen, setCartOpen] = useState(false)
  const [toast, setToast] = useState<string | null>(null)
  const cartCount = store.cart.reduce((sum, item) => sum + item.quantity, 0)
  const go = (path: string) => startTransition(() => navigate(path))
  const notify = (message: string) => setToast(message)
  useEffect(() => { if (!toast) return undefined; const timer = window.setTimeout(() => setToast(null), 3600); return () => window.clearTimeout(timer) }, [toast])
  const addToCart = (session: typeof store.sessions[number], museum: typeof store.museums[number], quantity: number, ticketCategory: TicketCategory) => { const unitPrice = ticketCategory === 'Niño' ? Math.round(session.price * .5) : ticketCategory === 'Adulto mayor' ? Math.round(session.price * .7) : session.price; store.addToCart({ key: `${session.id}-${ticketCategory}`, sessionId: session.id, museumId: museum.id, museumName: museum.name, date: session.date, time: session.time, quantity, unitPrice, ticketCategory }); notify(`${quantity} entrada(s) ${ticketCategory.toLowerCase()} agregada(s) al carrito.`) }
  const logout = () => { setRole('Visitante'); setCartOpen(false); go('/login'); notify('Sesión cerrada correctamente.') }
  const shell = (element: React.ReactNode) => <AppShell cartCount={cartCount} isAdmin={role === 'Administrador'} onLogout={logout} onOpenCart={() => setCartOpen(true)} onSwitchRole={() => { const next = role === 'Administrador' ? 'Visitante' : 'Administrador'; setRole(next); go(next === 'Administrador' ? '/admin' : '/inicio') }}><PageTransition>{element}</PageTransition><CartDrawer cart={store.cart} isOpen={cartOpen} onCheckout={() => { setCartOpen(false); go('/checkout') }} onClose={() => setCartOpen(false)} onUpdate={store.updateCartQuantity} /><Toast message={toast} onClose={() => setToast(null)} /></AppShell>
  return <Routes>
    <Route element={<Navigate replace to="/login" />} path="/" />
    <Route element={<AuthView key="login" mode="login" onAccess={setRole} />} path="/login" />
    <Route element={<AuthView key="register" mode="register" onAccess={setRole} />} path="/registro" />
    <Route element={shell(<CatalogView museums={store.museums} onAdd={addToCart} onOpenCart={() => setCartOpen(true)} sessions={store.sessions} showHero />)} path="/inicio" />
    <Route element={shell(<CatalogView museums={store.museums} onAdd={addToCart} onOpenCart={() => setCartOpen(true)} sessions={store.sessions} />)} path="/museos" />
    <Route element={shell(<NewsView />)} path="/noticias" />
    <Route element={<Navigate replace to="/inicio" />} path="/carrito" />
    <Route element={shell(<CheckoutView cart={store.cart} onBack={() => { setCartOpen(true); go('/inicio') }} onConfirm={() => { const created = store.checkout(); notify('¡Compra confirmada! Tus entradas digitales ya están disponibles.'); go('/reservas'); return created }} />)} path="/checkout" />
    <Route element={shell(<ReservationsView onTickets={() => go('/entradas')} reservations={store.reservations} />)} path="/reservas" />
    <Route element={shell(<TicketsView tickets={store.tickets} />)} path="/entradas" />
    <Route element={shell(<AccountView onReservations={() => go('/reservas')} onTickets={() => go('/entradas')} />)} path="/cuenta" />
    <Route element={shell(<AdminView {...store} />)} path="/admin/*" />
    <Route element={<Navigate replace to="/login" />} path="*" />
  </Routes>
}

function PageTransition({ children }: { children: React.ReactNode }) { return <ViewTransition default="none" enter="fade-in" exit="fade-out"><div>{children}</div></ViewTransition> }
function App() { return <BrowserRouter><RoutedApp /></BrowserRouter> }
export default App
