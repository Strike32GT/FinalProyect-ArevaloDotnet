import { Icon } from './Icon'

export function Pagination({ page, pageCount, onPageChange, total, label = 'resultados' }: { page: number; pageCount: number; onPageChange: (page: number) => void; total: number; label?: string }) {
  if (total === 0) return null
  return <nav aria-label={`Paginación de ${label}`} className="mt-6 flex flex-wrap items-center justify-between gap-3 border-t border-stone-100 pt-4"><span className="text-xs text-stone-500">Página {page} de {pageCount} · {total} {label}</span><div className="flex items-center gap-2"><button aria-label="Página anterior" className="rounded-lg border border-stone-200 p-2 disabled:cursor-not-allowed disabled:opacity-35" disabled={page === 1} onClick={() => onPageChange(page - 1)} type="button"><Icon name="arrow-left" size={16} /></button><span className="min-w-8 text-center text-xs font-bold text-emerald-950">{page}</span><button aria-label="Página siguiente" className="rounded-lg border border-stone-200 p-2 disabled:cursor-not-allowed disabled:opacity-35" disabled={page === pageCount} onClick={() => onPageChange(page + 1)} type="button"><Icon name="arrow-right" size={16} /></button></div></nav>
}
