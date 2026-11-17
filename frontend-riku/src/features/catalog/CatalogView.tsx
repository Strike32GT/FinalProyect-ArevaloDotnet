import { useMemo, useState } from 'react'
import { Icon } from '../../components/ui/Icon'
import { Pagination } from '../../components/ui/Pagination'
import { usePagination } from '../../hooks/usePagination'
import type { Museum, VisitSession } from '../../types'

type Props = { museums: Museum[]; sessions: VisitSession[]; onAdd: (session: VisitSession, museum: Museum, quantity: number) => void; onGoCart: () => void }

const kinds = ['Todos', 'Nacional', 'Privado'] as const

export function CatalogView({ museums, sessions, onAdd, onGoCart }: Props) {
  const [query, setQuery] = useState('')
  const [kind, setKind] = useState<(typeof kinds)[number]>('Todos')
  const [selected, setSelected] = useState<Museum | null>(null)
  const filtered = useMemo(() => museums.filter((museum) => museum.active && (kind === 'Todos' || museum.kind === kind) && `${museum.name} ${museum.district}`.toLowerCase().includes(query.toLowerCase())), [kind, museums, query])
  const pagination = usePagination(filtered, 4)

  if (selected) return <MuseumDetail museum={selected} sessions={sessions.filter((session) => session.museumId === selected.id)} onAdd={onAdd} onBack={() => setSelected(null)} onGoCart={onGoCart} />

  return <main>
    <section className="mx-auto grid max-w-7xl gap-12 px-4 py-14 sm:px-6 lg:grid-cols-[1.05fr_.95fr] lg:px-8 lg:py-22">
      <div className="self-center">
        <p className="mb-5 flex items-center gap-2 text-xs font-extrabold uppercase tracking-[.22em] text-terracotta"><span className="h-px w-7 bg-current" /> Cultura para todos</p>
        <h1 className="max-w-2xl font-display text-5xl leading-[.94] tracking-tight text-emerald-950 sm:text-7xl">Tu próxima historia <em className="font-normal text-terracotta">empieza aquí.</em></h1>
        <p className="mt-6 max-w-xl text-lg leading-8 text-stone-600">Descubre museos, elige el momento perfecto y reserva tu entrada en una experiencia simple y cercana.</p>
        <div className="mt-8 flex max-w-xl items-center gap-3 rounded-full border border-stone-200 bg-white p-1.5 pl-5 shadow-sm"><Icon name="search" /><input aria-label="Buscar museo" className="min-w-0 flex-1 bg-transparent text-sm outline-none placeholder:text-stone-400" onChange={(event) => { setQuery(event.target.value); pagination.resetPage() }} placeholder="Busca un museo o distrito" value={query} /><button className="rounded-full bg-terracotta px-5 py-3 text-sm font-bold text-white hover:bg-[#a9523b]" type="button">Buscar</button></div>
        <div className="mt-6 flex flex-wrap gap-5 text-sm text-stone-600"><span className="flex items-center gap-1.5"><Icon name="check" size={17} /> Confirmación inmediata</span><span className="flex items-center gap-1.5"><Icon name="check" size={17} /> Entradas desde S/ 0</span></div>
      </div>
      <div className="relative mx-auto min-h-100 w-full max-w-md lg:max-w-none">
        <div className="absolute right-0 top-0 h-96 w-[78%] overflow-hidden rounded-t-full rounded-bl-2xl shadow-[20px_22px_0_rgba(191,104,79,.18)]"><img alt="Sala de museo" className="h-full w-full object-cover" src="https://images.unsplash.com/photo-1577083552431-6e5fd01aa342?auto=format&fit=crop&w=1100&q=85" /></div>
        <div className="absolute bottom-4 left-0 h-43 w-32 rotate-[-5deg] overflow-hidden rounded-xl border-8 border-stone-50 shadow-xl"><img alt="Detalle de una pieza de museo" className="h-full w-full object-cover" src="https://images.unsplash.com/photo-1561214115-f2f134cc4912?auto=format&fit=crop&w=700&q=85" /></div>
        <div className="absolute bottom-1 right-0 grid h-17 w-17 place-items-center rounded-full bg-amber-300 font-display text-xl font-bold leading-3 text-emerald-950 rotate-12">R<br />K</div>
      </div>
    </section>
    <section className="border-y border-stone-200 bg-white"><div className="mx-auto flex max-w-7xl flex-col gap-3 px-4 py-4 sm:flex-row sm:items-center sm:justify-between sm:px-6 lg:px-8"><span className="text-sm font-semibold text-stone-500">Explora por tipo</span><div className="flex gap-2">{kinds.map((item) => <button className={`rounded-full border px-4 py-2 text-xs font-bold ${kind === item ? 'border-emerald-900 bg-emerald-900 text-white' : 'border-stone-200 text-stone-600 hover:border-emerald-900'}`} key={item} onClick={() => { setKind(item); pagination.resetPage() }} type="button">{item}</button>)}</div></div></section>
    <section className="mx-auto max-w-7xl px-4 py-16 sm:px-6 lg:px-8"><div className="mb-9 flex items-end justify-between gap-4"><div><p className="text-xs font-extrabold uppercase tracking-[.2em] text-terracotta">Para tu próxima salida</p><h2 className="mt-3 font-display text-4xl text-emerald-950 sm:text-5xl">Encuentra un museo <em className="font-normal text-terracotta">para ti.</em></h2></div><span className="hidden text-sm text-stone-500 sm:block">{filtered.length} espacios disponibles</span></div>
      {filtered.length ? <><div className="grid gap-5 sm:grid-cols-2 xl:grid-cols-4">{pagination.pageItems.map((museum) => <MuseumCard key={museum.id} museum={museum} onSelect={() => setSelected(museum)} />)}</div><Pagination label="museos" onPageChange={pagination.setPage} page={pagination.currentPage} pageCount={pagination.pageCount} total={pagination.total} /></> : <div className="rounded-2xl border border-dashed border-stone-300 bg-white py-18 text-center text-stone-500"><Icon name="search" size={28} /><p className="mt-3 font-display text-2xl text-emerald-950">No encontramos ese museo.</p><button className="mt-3 text-sm font-bold text-terracotta" onClick={() => { setKind('Todos'); setQuery(''); pagination.resetPage() }} type="button">Limpiar filtros</button></div>}
    </section>
  </main>
}

function MuseumCard({ museum, onSelect }: { museum: Museum; onSelect: () => void }) {
  return <article className="group overflow-hidden rounded-2xl border border-stone-200 bg-white transition hover:-translate-y-1 hover:shadow-xl"><div className="relative aspect-[1/.78] overflow-hidden"><img alt="" className="h-full w-full object-cover transition duration-500 group-hover:scale-105" src={museum.image} /><span className="absolute left-3 top-3 rounded-full bg-white/95 px-2.5 py-1 text-[10px] font-extrabold uppercase tracking-wider text-emerald-900">{museum.kind}</span></div><div className="p-5"><p className="text-[11px] font-bold uppercase tracking-wider text-terracotta">{museum.district}</p><h3 className="mt-2 min-h-13 font-display text-2xl leading-6 text-emerald-950">{museum.name}</h3><p className="mt-3 line-clamp-2 text-sm leading-6 text-stone-500">{museum.description}</p><button className="mt-5 flex items-center gap-1 text-sm font-bold text-emerald-900 hover:text-terracotta" onClick={onSelect} type="button">Ver disponibilidad <Icon name="arrow-right" size={17} /></button></div></article>
}

function MuseumDetail({ museum, sessions, onAdd, onBack, onGoCart }: { museum: Museum; sessions: VisitSession[]; onAdd: Props['onAdd']; onBack: () => void; onGoCart: () => void }) {
  const [selectedSession, setSelectedSession] = useState(sessions[0]?.id ?? '')
  const [quantity, setQuantity] = useState(1)
  const session = sessions.find((item) => item.id === selectedSession)
  return <main className="mx-auto max-w-6xl px-4 py-10 sm:px-6 lg:px-8"><button className="mb-7 flex items-center gap-1 text-sm font-bold text-emerald-900" onClick={onBack} type="button"><Icon name="arrow-left" size={18} /> Volver a explorar</button><div className="grid gap-10 lg:grid-cols-[.95fr_1.05fr]"><img alt={museum.name} className="h-82 w-full rounded-3xl object-cover lg:h-full" src={museum.image} /><div><span className="rounded-full bg-amber-100 px-3 py-1 text-xs font-bold text-emerald-900">Museo {museum.kind.toLowerCase()}</span><h1 className="mt-5 font-display text-5xl leading-none text-emerald-950">{museum.name}</h1><p className="mt-5 text-lg leading-8 text-stone-600">{museum.description}</p><div className="mt-8 rounded-2xl border border-stone-200 bg-white p-5"><h2 className="font-display text-2xl text-emerald-950">Elige tu visita</h2><div className="mt-4 grid gap-3">{sessions.map((item) => <button className={`flex items-center justify-between rounded-xl border p-4 text-left ${selectedSession === item.id ? 'border-emerald-900 bg-emerald-50' : 'border-stone-200 hover:border-emerald-600'}`} key={item.id} onClick={() => setSelectedSession(item.id)} type="button"><span><strong className="block text-emerald-950">{item.date} · {item.time}</strong><small className="text-stone-500">{item.available} cupos disponibles</small></span><strong className="text-terracotta">{item.price ? `S/ ${item.price}` : 'Gratis'}</strong></button>)}</div>{session ? <div className="mt-5 flex flex-wrap items-center justify-between gap-4 border-t border-stone-100 pt-5"><div className="flex items-center rounded-full border border-stone-200"><button className="px-3 py-2 text-lg" onClick={() => setQuantity((value) => Math.max(1, value - 1))} type="button">−</button><span className="w-8 text-center text-sm font-bold">{quantity}</span><button className="px-3 py-2 text-lg" onClick={() => setQuantity((value) => Math.min(session.available, value + 1))} type="button">+</button></div><button className="rounded-full bg-emerald-900 px-5 py-3 text-sm font-bold text-white hover:bg-emerald-800" onClick={() => { onAdd(session, museum, quantity); onGoCart() }} type="button">Agregar al carrito · S/ {session.price * quantity}</button></div> : <p className="mt-5 text-sm text-stone-500">No hay sesiones programadas para este museo.</p>}</div></div></div></main>
}
