import { useEffect, useState } from 'react'
import { Pagination } from '../../components/ui/Pagination'
import { usePagination } from '../../hooks/usePagination'
import type { NewsArticle } from '../../api/riku-api'

export function NewsView({ news }: { news: NewsArticle[] }) {
  const [active, setActive] = useState(0)
  const pagination = usePagination(news, 3)
  useEffect(() => {
    if (news.length < 2) return undefined
    const timer = window.setInterval(() => setActive((value) => (value + 1) % news.length), 5000)
    return () => window.clearInterval(timer)
  }, [news.length])
  if (!news.length) return <main className="mx-auto max-w-7xl px-5 py-16 sm:px-7 lg:px-9"><section className="rounded-3xl border border-dashed border-stone-300 bg-white p-12 text-center"><h1 className="font-display text-4xl text-emerald-950">Próximamente habrá nuevas historias</h1><p className="mt-3 text-stone-600">Aún no hay noticias publicadas para mostrar.</p></section></main>
  const activeIndex = Math.min(active, news.length - 1)
  const item = news[activeIndex]
  const date = (value: string, long = false) => new Date(value).toLocaleDateString('es-PE', long ? { day: 'numeric', month: 'long', year: 'numeric' } : { day: 'numeric', month: 'short', year: 'numeric' })
  return <main className="mx-auto max-w-7xl px-5 py-12 sm:px-7 lg:px-9"><article className="relative min-h-130 overflow-hidden rounded-[2.5rem] bg-emerald-950"><img alt="" className="absolute inset-0 h-full w-full object-cover opacity-65 transition-opacity duration-700" key={item.imageUrl} src={item.imageUrl} /><div className="absolute inset-0 bg-gradient-to-t from-emerald-950 via-emerald-950/25 to-transparent" /><div className="absolute bottom-0 left-0 right-0 p-7 text-white sm:p-12"><p className="text-xs font-bold uppercase tracking-[.18em] text-amber-300">{date(item.publishedAt, true)}</p><h1 className="riku-title-reveal mt-4 max-w-2xl font-display text-4xl leading-none sm:text-6xl">{item.title}</h1><p className="mt-5 max-w-xl text-sm leading-6 text-white/75">{item.summary}</p><div className="mt-8 flex gap-2">{news.map((entry, index) => <button aria-label={`Noticia ${index + 1}: ${entry.title}`} className={'h-2 rounded-full transition-all ' + (activeIndex === index ? 'w-9 bg-amber-300' : 'w-3 bg-white/55')} key={entry.id} onClick={() => setActive(index)} type="button" />)}</div></div></article><div className="mt-9 grid gap-4 md:grid-cols-2 xl:grid-cols-3">{pagination.pageItems.map((entry) => { const index = news.indexOf(entry); return <button className={'overflow-hidden rounded-2xl border text-left transition ' + (activeIndex === index ? 'border-emerald-900 shadow-lg' : 'border-stone-200 bg-white hover:border-emerald-600')} key={entry.id} onClick={() => setActive(index)} type="button"><img alt="" className="h-28 w-full object-cover" loading="lazy" src={entry.imageUrl} /><div className="p-4"><p className="text-[10px] font-bold uppercase tracking-wider text-terracotta">{date(entry.publishedAt)}</p><h2 className="mt-2 font-display text-lg leading-5 text-emerald-950">{entry.title}</h2></div></button> })}</div><Pagination label="noticias" onPageChange={pagination.setPage} page={pagination.currentPage} pageCount={pagination.pageCount} total={pagination.total} /></main>
}
