import { useState } from 'react'
import { AppShell, type View } from './components/layout/AppShell'
import { AccountView } from './features/account/AccountView'
import { AdminView } from './features/administration/AdminView'
import { CatalogView } from './features/catalog/CatalogView'
import { CartView, CheckoutView, ReservationsView, TicketsView } from './features/reservations/ReservationViews'
import { useRikuStore } from './hooks/useRikuStore'

function App() {
  const store = useRikuStore()
  const [view, setView] = useState<View>('explore')
  const [isAdmin, setIsAdmin] = useState(false)
  const cartCount = store.cart.reduce((sum, item) => sum + item.quantity, 0)
  const addToCart = (session: typeof store.sessions[number], museum: typeof store.museums[number], quantity: number) => store.addToCart({ sessionId: session.id, museumId: museum.id, museumName: museum.name, date: session.date, time: session.time, quantity, unitPrice: session.price })
  const checkout = () => { const created = store.checkout(); setView('reservations'); return created }
  const content = view === 'explore' ? <CatalogView museums={store.museums} onAdd={addToCart} onGoCart={() => setView('cart')} sessions={store.sessions} />
    : view === 'cart' ? <CartView cart={store.cart} onCheckout={() => setView('checkout')} onExplore={() => setView('explore')} onUpdate={store.updateCartQuantity} />
      : view === 'checkout' ? <CheckoutView cart={store.cart} onBack={() => setView('cart')} onConfirm={checkout} />
        : view === 'reservations' ? <ReservationsView onTickets={() => setView('tickets')} reservations={store.reservations} />
          : view === 'tickets' ? <TicketsView tickets={store.tickets} />
            : view === 'account' ? <AccountView onReservations={() => setView('reservations')} onTickets={() => setView('tickets')} />
              : <AdminView {...store} />
  return <AppShell cartCount={cartCount} isAdmin={isAdmin} onNavigate={setView} onSwitchRole={() => { setIsAdmin((value) => !value); setView(isAdmin ? 'explore' : 'admin') }} view={view}>{content}</AppShell>
}

export default App
