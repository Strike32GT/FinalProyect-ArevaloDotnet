import { useEffect, useState } from 'react'
import image1 from '../../assets/imagen1.jpg'
import image2 from '../../assets/imagen2.jpg'
import image3 from '../../assets/imagen3.jpg'
import image4 from '../../assets/imagen4.jpg'
import image5 from '../../assets/imagen5.jpg'
import { Pagination } from '../../components/ui/Pagination'
import { usePagination } from '../../hooks/usePagination'

const news = [
  { image: image1, date: '12 de noviembre de 2026', title: 'Noches de museo: una nueva forma de recorrer Lima', text: 'Museos participantes extienden sus horarios para vivir el arte al caer la tarde.' },
  { image: image2, date: '10 de noviembre de 2026', title: 'Talleres familiares para mirar y crear juntos', text: 'Actividades prácticas para que niñas, niños y adultos compartan una mañana cultural.' },
  { image: image3, date: '8 de noviembre de 2026', title: 'Pachacamac abre una ruta especial de temporada', text: 'Conoce nuevas historias de uno de los paisajes arqueológicos más importantes del país.' },
  { image: image4, date: '5 de noviembre de 2026', title: 'Conversaciones con artistas contemporáneos', text: 'Una programación de encuentros abiertos para acercarse a las obras desde otras voces.' },
  { image: image5, date: '2 de noviembre de 2026', title: 'Entrada libre para celebrar nuestra cultura', text: 'Consulta los museos y horarios incluidos en la jornada cultural de este mes.' },
]

export function NewsView() {
  const [active, setActive] = useState(0)
  const pagination = usePagination(news, 3)
  useEffect(() => { const timer = window.setInterval(() => setActive((value) => (value + 1) % news.length), 5000); return () => window.clearInterval(timer) }, [])
  const item = news[active]
  return <main className="mx-auto max-w-7xl px-5 py-12 sm:px-7 lg:px-9"><div className="text-center"><p className="text-xs font-bold uppercase tracking-[.22em] text-terracotta">Agenda cultural</p><h1 className="mt-3 font-display text-5xl text-emerald-950">Noticias para seguir mirando</h1><p className="mx-auto mt-4 max-w-xl text-stone-500">Novedades, aperturas y experiencias de los museos que forman parte de Riku.</p></div><article className="relative mt-10 min-h-130 overflow-hidden rounded-[2.5rem] bg-emerald-950"><img alt="" className="absolute inset-0 h-full w-full object-cover opacity-65 transition-opacity duration-700" key={item.image} src={item.image} /><div className="absolute inset-0 bg-gradient-to-t from-emerald-950 via-emerald-950/25 to-transparent" /><div className="absolute bottom-0 left-0 right-0 p-7 text-white sm:p-12"><p className="text-xs font-bold uppercase tracking-[.18em] text-amber-300">{item.date}</p><h2 className="mt-4 max-w-2xl font-display text-4xl leading-none sm:text-6xl">{item.title}</h2><p className="mt-5 max-w-xl text-sm leading-6 text-white/75">{item.text}</p><div className="mt-8 flex gap-2">{news.map((entry, index) => <button aria-label={`Noticia ${index + 1}`} className={`h-2 rounded-full transition-all ${active === index ? 'w-9 bg-amber-300' : 'w-3 bg-white/55'}`} key={entry.title} onClick={() => setActive(index)} type="button" />)}</div></div></article><div className="mt-9 grid gap-4 md:grid-cols-2 xl:grid-cols-3">{pagination.pageItems.map((entry) => { const index = news.indexOf(entry); return <button className={`overflow-hidden rounded-2xl border text-left transition ${active === index ? 'border-emerald-900 shadow-lg' : 'border-stone-200 bg-white hover:border-emerald-600'}`} key={entry.title} onClick={() => setActive(index)} type="button"><img alt="" className="h-28 w-full object-cover" src={entry.image} /><div className="p-4"><p className="text-[10px] font-bold uppercase tracking-wider text-terracotta">{entry.date}</p><h3 className="mt-2 font-display text-lg leading-5 text-emerald-950">{entry.title}</h3></div></button> })}</div><Pagination label="noticias" onPageChange={pagination.setPage} page={pagination.currentPage} pageCount={pagination.pageCount} total={pagination.total} /></main>
}
