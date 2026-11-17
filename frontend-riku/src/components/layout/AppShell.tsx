import rikuLogo from '../../assets/riku-logo-concept.png'
import type { ReactNode } from 'react'
import { Icon } from '../ui/Icon'

export type View = 'explore' | 'cart' | 'checkout' | 'reservations' | 'tickets' | 'account' | 'admin'

export function AppShell({ children, view, cartCount, onNavigate, isAdmin, onSwitchRole }: { children: ReactNode; view: View; cartCount: number; onNavigate: (view: View) => void; isAdmin: boolean; onSwitchRole: () => void }) {
  return <div className="min-h-screen bg-stone-50 text-stone-800">
    <header className="sticky top-0 z-40 border-b border-stone-200 bg-stone-50/95 backdrop-blur">
      <div className="mx-auto flex h-18 max-w-7xl items-center justify-between px-4 sm:px-6 lg:px-8">
        <button className="flex h-11 w-28 items-center" onClick={() => onNavigate('explore')} type="button"><img alt="Riku" className="max-h-11 max-w-full object-contain" src={rikuLogo} /></button>
        <nav className="hidden items-center gap-7 text-sm font-semibold text-stone-600 md:flex">
          <button className={view === 'explore' ? 'text-emerald-900' : 'hover:text-emerald-900'} onClick={() => onNavigate('explore')} type="button">Explorar</button>
          <button className={view === 'reservations' ? 'text-emerald-900' : 'hover:text-emerald-900'} onClick={() => onNavigate('reservations')} type="button">Mis reservas</button>
          <button className={view === 'tickets' ? 'text-emerald-900' : 'hover:text-emerald-900'} onClick={() => onNavigate('tickets')} type="button">Mis entradas</button>
        </nav>
        <div className="flex items-center gap-2">
          <button aria-label="Abrir carrito" className="relative rounded-full border border-stone-200 p-2.5 text-emerald-900 hover:bg-white" onClick={() => onNavigate('cart')} type="button"><Icon name="cart" size={19} />{cartCount > 0 ? <span className="absolute -right-1 -top-1 grid h-5 min-w-5 place-items-center rounded-full bg-terracotta px-1 text-[10px] font-bold text-white">{cartCount}</span> : null}</button>
          <button className="rounded-full bg-emerald-900 px-4 py-2.5 text-sm font-bold text-white hover:bg-emerald-800" onClick={() => onNavigate(isAdmin ? 'admin' : 'account')} type="button">{isAdmin ? 'Administración' : 'Mi cuenta'}</button>
          <button className="hidden rounded-full border border-stone-300 px-3 py-2 text-xs font-bold text-stone-600 sm:block" onClick={onSwitchRole} type="button">{isAdmin ? 'Ver visitante' : 'Demo admin'}</button>
        </div>
      </div>
    </header>
    {children}
  </div>
}
