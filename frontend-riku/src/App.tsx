import { startTransition, useState, ViewTransition } from 'react'
import { BrowserRouter, Navigate, Route, Routes, useNavigate } from 'react-router-dom'
import { AppShell } from './components/layout/AppShell'
import { AccountView } from './features/account/AccountView'
import { AdminView } from './features/administration/AdminView'
import { AuthView } from './features/auth/AuthView'
import { CatalogView } from './features/catalog/CatalogView'
import { CartView, CheckoutView, ReservationsView, TicketsView } from './features/reservations/ReservationViews'
import { useRikuStore } from './hooks/useRikuStore'
import type { Role } from './types'

function RoutedApp() {
  const store = useRikuStore()
  const navigate = useNavigate()
  const [role, setRole] = useState<Role>('Visitante')
  const cartCount = store.cart.reduce((sum, item) => sum + item.quantity, 0)
  const go = (path: string) => startTransition(() => navigate(path))
  const addToCart = (session: typeof store.sessions[number], museum: typeof store.museums[number], quantity: number) => store.addToCart({ sessionId: session.id, museumId: museum.id, museumName: museum.name, date: session.date, time: session.time, quantity, unitPrice: session.price })
  const shell = (element: React.ReactNode) => <AppShell cartCount={cartCount} isAdmin={role === 'Administrador'} onSwitchRole={() => { const next = role === 'Administrador' ? 'Visitante' : 'Administrador'; setRole(next); go(next === 'Administrador' ? '/admin' : '/inicio') }}><PageTransition>{element}</PageTransition></AppShell>
  return <Routes>
    <Route element={<Navigate replace to="/login" />} path="/" />
    <Route element={<AuthView key="login" mode="login" onAccess={setRole} />} path="/login" />
    <Route element={<AuthView key="register" mode="register" onAccess={setRole} />} path="/registro" />
    <Route element={shell(<CatalogView museums={store.museums} onAdd={addToCart} onGoCart={() => go('/carrito')} sessions={store.sessions} />)} path="/inicio" />
    <Route element={shell(<CartView cart={store.cart} onCheckout={() => go('/checkout')} onExplore={() => go('/inicio')} onUpdate={store.updateCartQuantity} />)} path="/carrito" />
    <Route element={shell(<CheckoutView cart={store.cart} onBack={() => go('/carrito')} onConfirm={() => { const created = store.checkout(); go('/reservas'); return created }} />)} path="/checkout" />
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
