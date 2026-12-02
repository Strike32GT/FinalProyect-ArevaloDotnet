import { useState, type FormEvent } from 'react'
import { Icon } from '../../components/ui/Icon'
import { ModalDialog } from '../../components/ui/ModalDialog'
import { Pagination } from '../../components/ui/Pagination'
import { usePagination } from '../../hooks/usePagination'
import type { Museum, MuseumTicketType, TicketPrice } from '../../types'

type Draft = { id: string; museumId: string; name: string; description: string; minAge: number | null; maxAge: number | null; active: boolean; price: number; validFrom: string }
type Props = {
  museums: Museum[]
  ticketTypes: MuseumTicketType[]
  notify: (message: string) => void
  saveTicketType: (value: Draft) => Promise<void>
  deleteTicketPrice: (ticketTypeId: string, priceId: string) => Promise<void>
}
const today = () => new Date().toISOString().slice(0, 10)
const dayAfter = (date: string) => {
  const [year, month, day] = date.split('-').map(Number)
  return new Date(Date.UTC(year, month - 1, day + 1)).toISOString().slice(0, 10)
}
const blankDraft = (museumId: string): Draft => ({ id: `new-${Date.now()}`, museumId, name: '', description: '', minAge: null, maxAge: null, active: true, price: 0, validFrom: today() })

export function PricesManager({ museums, ticketTypes, saveTicketType, deleteTicketPrice, notify }: Props) {
  const [editing, setEditing] = useState<Draft | null>(null)
  const [removing, setRemoving] = useState<{ ticketTypeId: string; price: TicketPrice } | null>(null)
  const [query, setQuery] = useState('')
  const normalizedQuery = query.trim().toLocaleLowerCase('es-PE')
  const visibleTypes = ticketTypes.filter((item) => !normalizedQuery || [item.name, item.description, museums.find((museum) => museum.id === item.museumId)?.name ?? '', item.active ? 'activo' : 'inactivo'].some((value) => value.toLocaleLowerCase('es-PE').includes(normalizedQuery)))
  const pagination = usePagination(visibleTypes, 6)

  const edit = (item: MuseumTicketType) => {
    const currentDate = today()
    const validFrom = item.currentPrice?.validFrom && item.currentPrice.validFrom >= currentDate
      ? dayAfter(item.currentPrice.validFrom)
      : currentDate
    setEditing({ id: item.id, museumId: item.museumId, name: item.name, description: item.description, minAge: item.minAge, maxAge: item.maxAge, active: item.active, price: item.currentPrice?.amount ?? 0, validFrom })
  }
  const save = async (draft: Draft) => {
    try { await saveTicketType(draft); setEditing(null); notify('Tarifa guardada correctamente.') }
    catch (cause) { window.alert(cause instanceof Error ? cause.message : 'No se pudo guardar el tipo de entrada.') }
  }
  const deactivate = async () => {
    if (!removing) return
    try { await deleteTicketPrice(removing.ticketTypeId, removing.price.id); setRemoving(null); notify('Tarifa desactivada correctamente.') }
    catch (cause) { window.alert(cause instanceof Error ? cause.message : 'No se pudo desactivar la tarifa.') }
  }

  return <main>
    <header className="mb-6 flex flex-wrap items-end justify-between gap-4"><div><p className="text-xs font-extrabold uppercase tracking-[.2em] text-terracotta">Administración</p><h1 className="mt-2 font-display text-4xl text-emerald-950">Tipos de entrada y tarifas</h1><p className="mt-2 text-sm text-stone-500">Las nuevas tarifas conservan el historial usado por reservas anteriores.</p></div><button className="flex items-center gap-2 rounded-full bg-emerald-950 px-4 py-3 text-sm font-bold text-white hover:bg-emerald-800" onClick={() => setEditing(blankDraft(museums[0]?.id ?? ''))} type="button"><Icon name="plus" size={17} /> Nuevo tipo</button></header>
    <label className="mb-5 block max-w-md" htmlFor="admin-search-prices"><span className="mb-2 block text-sm font-bold text-emerald-950">Buscar en tarifas</span><span className="flex items-center gap-2 rounded-2xl border border-stone-300 bg-white px-4 py-3 shadow-sm transition-colors focus-within:border-emerald-900"><Icon name="search" size={18} /><input autoCapitalize="none" className="min-w-0 flex-1 bg-transparent text-base text-stone-800 outline-none placeholder:text-stone-400" id="admin-search-prices" name="search" onChange={(event) => setQuery(event.target.value)} placeholder="Escribe para filtrar…" spellCheck={false} type="search" value={query} /></span></label>
    {ticketTypes.length ? <div className="overflow-x-auto rounded-2xl bg-white shadow-sm"><table className="w-full min-w-180 text-center text-sm"><thead className="border-b border-stone-100 text-xs uppercase tracking-wider text-stone-500"><tr>{['Tipo', 'Museo', 'Rango de edad', 'Tarifa vigente', 'Estado', 'Acciones'].map((column) => <th className="px-5 py-4 font-bold" key={column}>{column}</th>)}</tr></thead><tbody className="divide-y divide-stone-100 text-stone-600">{pagination.pageItems.length ? pagination.pageItems.map((item) => <tr key={item.id}><td className="px-4 py-4 text-left"><strong className="block text-emerald-950">{item.name}</strong><small>{item.description}</small></td><td>{museums.find((museum) => museum.id === item.museumId)?.name ?? 'Museo'}</td><td>{item.minAge ?? '—'} – {item.maxAge ?? 'más'}</td><td>{item.currentPrice ? `${item.currentPrice.currency} ${item.currentPrice.amount.toFixed(2)}` : 'Sin tarifa activa'}</td><td><span className={'rounded-full px-2.5 py-1 text-[10px] font-extrabold uppercase ' + (item.active ? 'bg-emerald-100 text-emerald-800' : 'bg-stone-200 text-stone-600')}>{item.active ? 'Activo' : 'Inactivo'}</span></td><td><div className="flex justify-center gap-2"><button aria-label="Editar tipo y tarifa" className="rounded-lg bg-sky-50 p-2 text-sky-700" onClick={() => edit(item)} type="button"><Icon name="edit" size={17} /></button>{item.currentPrice ? <button aria-label="Eliminar tarifa vigente" className="rounded-lg bg-red-50 p-2 text-red-600 hover:bg-red-100" onClick={() => setRemoving({ ticketTypeId: item.id, price: item.currentPrice! })} type="button"><Icon name="trash" size={17} /></button> : null}</div></td></tr>) : <tr><td className="px-5 py-10 text-sm text-stone-500" colSpan={6}>No encontramos tarifas que coincidan con la búsqueda.</td></tr>}</tbody></table><div className="px-5 pb-4"><Pagination label="tarifas" onPageChange={pagination.setPage} page={pagination.currentPage} pageCount={pagination.pageCount} total={pagination.total} /></div></div> : <div className="rounded-2xl border border-dashed border-stone-300 bg-white p-10 text-center text-stone-500">No hay tipos de entrada registrados.</div>}
    {editing ? <TicketTypeDialog initial={editing} isNew={!/^[0-9a-f-]{36}$/i.test(editing.id)} museums={museums} onClose={() => setEditing(null)} onSave={(draft) => void save(draft)} /> : null}
    {removing ? <ConfirmDialog description={`Eliminarás la tarifa ${removing.price.currency} ${removing.price.amount.toFixed(2)}. Su histórico se conservará para las reservas ya emitidas.`} onCancel={() => setRemoving(null)} onConfirm={() => void deactivate()} /> : null}
  </main>
}

function TicketTypeDialog({ initial, isNew, museums, onSave, onClose }: { initial: Draft; isNew: boolean; museums: Museum[]; onSave: (draft: Draft) => void; onClose: () => void }) {
  const [draft, setDraft] = useState(initial)
  const submit = (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); onSave(draft) }
  return <Modal title={isNew ? 'Nuevo tipo de entrada' : 'Editar tipo de entrada'} onClose={onClose}><form onSubmit={submit}>
    <div className="grid gap-4 sm:grid-cols-2"><label className="grid gap-1.5 text-sm font-bold text-stone-700">Museo<select className="rounded-xl border border-stone-200 px-3 py-2.5 font-normal" value={draft.museumId} onChange={(event) => setDraft({ ...draft, museumId: event.target.value })} required>{museums.map((museum) => <option key={museum.id} value={museum.id}>{museum.name}</option>)}</select></label><Field label="Nombre" value={draft.name} onChange={(name) => setDraft({ ...draft, name })} required /><Field label="Edad mínima" value={draft.minAge ?? ''} onChange={(value) => setDraft({ ...draft, minAge: value === '' ? null : Number(value) })} type="number" min={0} max={150} /><Field label="Edad máxima" value={draft.maxAge ?? ''} onChange={(value) => setDraft({ ...draft, maxAge: value === '' ? null : Number(value) })} type="number" min={0} max={150} /><Field label={isNew ? 'Tarifa inicial (PEN)' : 'Nueva tarifa (PEN)'} value={draft.price} onChange={(value) => setDraft({ ...draft, price: Number(value) })} type="number" min={0} step="0.01" required /><Field label="Vigente desde" value={draft.validFrom} onChange={(validFrom) => setDraft({ ...draft, validFrom })} type="date" required /><label className="mt-1 flex items-center gap-2 text-sm font-semibold text-stone-700"><input checked={draft.active} onChange={(event) => setDraft({ ...draft, active: event.target.checked })} type="checkbox" /> Tipo activo</label></div>
    <label className="mt-4 grid gap-1.5 text-sm font-bold text-stone-700">Descripción<textarea className="min-h-20 rounded-xl border border-stone-200 px-3 py-2.5 font-normal" value={draft.description} onChange={(event) => setDraft({ ...draft, description: event.target.value })} maxLength={250} /></label>
    <div className="mt-6 flex justify-end gap-3"><button className="rounded-full border border-stone-200 px-4 py-2.5 text-sm font-bold text-stone-600" onClick={onClose} type="button">Cancelar</button><button className="rounded-full bg-terracotta px-5 py-2.5 text-sm font-bold text-white" type="submit">Guardar</button></div>
  </form></Modal>
}

function Field({ label, value, onChange, type = 'text', min, max, step, required = false }: { label: string; value: string | number; onChange: (value: string) => void; type?: string; min?: number; max?: number; step?: string; required?: boolean }) { return <label className="grid gap-1.5 text-sm font-bold text-stone-700">{label}<input className="rounded-xl border border-stone-200 px-3 py-2.5 font-normal outline-none focus:border-emerald-900" value={value} onChange={(event) => onChange(event.target.value)} type={type} min={min} max={max} step={step} required={required} /></label> }
function Modal({ title, children, onClose }: { title: string; children: React.ReactNode; onClose: () => void }) { return <ModalDialog onClose={onClose} title={title}>{children}</ModalDialog> }
function ConfirmDialog({ description, onConfirm, onCancel }: { description: string; onConfirm: () => void; onCancel: () => void }) { return <ModalDialog closeLabel="Cancelar eliminación" onClose={onCancel} size="compact" title="¿Eliminar tarifa?"><p className="text-sm text-stone-600">{description}</p><div className="mt-6 flex justify-end gap-3"><button autoFocus className="rounded-full border border-stone-200 px-4 py-2 text-sm font-bold" onClick={onCancel} type="button">Cancelar</button><button className="rounded-full bg-red-600 px-4 py-2 text-sm font-bold text-white" onClick={onConfirm} type="button">Sí, eliminar</button></div></ModalDialog> }
