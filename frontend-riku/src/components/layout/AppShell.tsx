import type { ReactNode } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import rikuLogo from '../../assets/riku-logo-concept.png'
import { Icon } from '../ui/Icon'

export function AppShell({ children, cartCount, isAdmin, onSwitchRole }: { children: ReactNode; cartCount: number; isAdmin: boolean; onSwitchRole: () => void }) {
  const navigate = useNavigate()
  const location = useLocation()
  const isActive = (path: string) => location.pathname === path
  return <div className="min-h-screen bg-stone-50 text-stone-800">
    <header className="sticky top-0 z-40 border-b border-stone-200 bg-stone-50/95 backdrop-blur" style={{ viewTransitionName: 'persistent-nav' }}>
      <div className="mx-auto flex h-18 max-w-7xl items-center justify-between px-4 sm:px-6 lg:px-8">
        <button className="flex h-11 w-28 items-center" onClick={() => navigate('/inicio')} type="button"><img alt="Riku" className="max-h-11 max-w-full object-contain" src={rikuLogo} /></button>
        <nav className="hidden items-center gap-7 text-sm font-semibold text-stone-600 md:flex"><button className={isActive('/inicio') ? 'text-emerald-900' : 'hover:text-emerald-900'} onClick={() => navigate('/inicio')} type="button">Explorar</button><button className={isActive('/reservas') ? 'text-emerald-900' : 'hover:text-emerald-900'} onClick={() => navigate('/reservas')} type="button">Mis reservas</button><button className={isActive('/entradas') ? 'text-emerald-900' : 'hover:text-emerald-900'} onClick={() => navigate('/entradas')} type="button">Mis entradas</button></nav>
        <div className="flex items-center gap-2"><button aria-label="Abrir carrito" className="relative rounded-full border border-stone-200 p-2.5 text-emerald-900 hover:bg-white" onClick={() => navigate('/carrito')} type="button"><Icon name="cart" size={19} />{cartCount > 0 ? <span className="absolute -right-1 -top-1 grid h-5 min-w-5 place-items-center rounded-full bg-terracotta px-1 text-[10px] font-bold text-white">{cartCount}</span> : null}</button><button className="rounded-full bg-emerald-900 px-4 py-2.5 text-sm font-bold text-white hover:bg-emerald-800" onClick={() => navigate(isAdmin ? '/admin' : '/cuenta')} type="button">{isAdmin ? 'Administración' : 'Mi cuenta'}</button><button className="rounded-full border border-stone-300 px-3 py-2 text-xs font-bold text-stone-600" onClick={onSwitchRole} type="button">{isAdmin ? 'Visitante' : 'Admin'}</button></div>
      </div>
    </header>{children}
  </div>
}
