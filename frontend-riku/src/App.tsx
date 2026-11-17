import { useState } from 'react'
import rikuLogo from './assets/riku-logo-concept.png'
import './App.css'

type MuseumType = 'Todos' | 'Nacional' | 'Privado' | 'Gratis'

type IconName =
  | 'arrow-right'
  | 'bookmark'
  | 'check'
  | 'menu'
  | 'search'
  | 'ticket'
  | 'user'
  | 'x'

type Museum = {
  id: number
  name: string
  type: 'Nacional' | 'Privado'
  location: string
  price: string
  schedule: string
  image: string
  free?: boolean
}

const categories: MuseumType[] = ['Todos', 'Nacional', 'Privado', 'Gratis']

const museums: Museum[] = [
  {
    id: 1,
    name: 'Museo de Arte de Lima',
    type: 'Nacional',
    location: 'Cercado de Lima',
    price: 'S/ 30 por adulto',
    schedule: 'Martes a domingo',
    image: 'https://images.unsplash.com/photo-1564399579883-451a5d44ec08?auto=format&fit=crop&w=1200&q=85',
  },
  {
    id: 2,
    name: 'Museo Larco',
    type: 'Privado',
    location: 'Pueblo Libre, Lima',
    price: 'S/ 40 por adulto',
    schedule: 'Todos los días',
    image: 'https://images.unsplash.com/photo-1554907984-15263bfd63bd?auto=format&fit=crop&w=1200&q=85',
  },
  {
    id: 3,
    name: 'Museo de Sitio Pachacamac',
    type: 'Nacional',
    location: 'Lurín, Lima',
    price: 'S/ 15 por adulto',
    schedule: 'Martes a domingo',
    image: 'https://images.unsplash.com/photo-1561214115-f2f134cc4912?auto=format&fit=crop&w=1200&q=85',
  },
  {
    id: 4,
    name: 'Museo Nacional de la Cultura Peruana',
    type: 'Nacional',
    location: 'Cercado de Lima',
    price: 'Entrada libre',
    schedule: 'Martes a domingo',
    image: 'https://images.unsplash.com/photo-1577083552431-6e5fd01aa342?auto=format&fit=crop&w=1200&q=85',
    free: true,
  },
]

function Icon({ name, size = 20 }: { name: IconName; size?: number }) {
  const common = {
    width: size,
    height: size,
    viewBox: '0 0 24 24',
    fill: 'none',
    stroke: 'currentColor',
    strokeWidth: 1.8,
    strokeLinecap: 'round' as const,
    strokeLinejoin: 'round' as const,
    'aria-hidden': true,
  }

  const paths: Record<IconName, React.ReactNode> = {
    'arrow-right': <path d="M5 12h14M13 6l6 6-6 6" />,
    bookmark: <path d="M6.5 4.75A1.75 1.75 0 0 1 8.25 3h7.5a1.75 1.75 0 0 1 1.75 1.75V21l-5.5-3.5L6.5 21V4.75Z" />,
    check: <path d="m5 12.5 4.25 4.25L19.5 6.5" />,
    menu: <path d="M4 7h16M4 12h16M4 17h16" />,
    search: <><circle cx="10.8" cy="10.8" r="6.3" /><path d="m16 16 4 4" /></>,
    ticket: <><path d="M4 8.3A2.3 2.3 0 0 0 6.3 6H19a1 1 0 0 1 1 1v3.1a2.4 2.4 0 0 0 0 3.8V17a1 1 0 0 1-1 1H6.3A2.3 2.3 0 0 0 4 15.7V8.3Z" /><path d="M12 7.5v9" /></>,
    user: <><circle cx="12" cy="8" r="3.5" /><path d="M4.5 21a7.5 7.5 0 0 1 15 0" /></>,
    x: <path d="m6 6 12 12M18 6 6 18" />,
  }

  return <svg {...common}>{paths[name]}</svg>
}

function MuseumCard({ museum }: { museum: Museum }) {
  const [isSaved, setIsSaved] = useState(false)

  return (
    <article className="museum-card">
      <div className="museum-card__image-wrap">
        <img src={museum.image} alt="" className="museum-card__image" />
        <span className="museum-card__type">
          {museum.type === 'Nacional' ? 'Museo nacional' : 'Museo privado'}
        </span>
        {museum.free ? <span className="museum-card__free">Entrada libre</span> : null}
        <button
          className={`bookmark-button${isSaved ? ' is-saved' : ''}`}
          type="button"
          aria-label={isSaved ? `Quitar ${museum.name} de guardados` : `Guardar ${museum.name}`}
          aria-pressed={isSaved}
          onClick={() => setIsSaved((saved) => !saved)}
        >
          <Icon name="bookmark" size={18} />
        </button>
      </div>
      <div className="museum-card__body">
        <p className="museum-card__location">{museum.location}</p>
        <h3>{museum.name}</h3>
        <div className="museum-card__details">
          <span>{museum.price}</span><span aria-hidden="true">·</span><span>{museum.schedule}</span>
        </div>
        <button className="text-button" type="button">Ver museo <Icon name="arrow-right" size={17} /></button>
      </div>
    </article>
  )
}

function App() {
  const [query, setQuery] = useState('')
  const [category, setCategory] = useState<MuseumType>('Todos')
  const [menuOpen, setMenuOpen] = useState(false)
  const normalizedQuery = query.trim().toLocaleLowerCase('es-PE')
  const filteredMuseums = museums.filter((museum) => {
    const matchesCategory = category === 'Todos' || (category === 'Gratis' ? museum.free : museum.type === category)
    const searchableText = `${museum.name} ${museum.location}`.toLocaleLowerCase('es-PE')
    return matchesCategory && searchableText.includes(normalizedQuery)
  })

  const scrollToMuseums = () => {
    document.getElementById('museos')?.scrollIntoView({ behavior: 'smooth', block: 'start' })
    setMenuOpen(false)
  }

  return (
    <div className="app-shell">
      <header className="site-header">
        <a className="brand" href="#inicio" aria-label="Riku, inicio"><img src={rikuLogo} alt="Riku" /></a>
        <button className="menu-button" type="button" aria-label="Abrir navegación" aria-expanded={menuOpen} onClick={() => setMenuOpen((open) => !open)}>
          {menuOpen ? <Icon name="x" /> : <Icon name="menu" />}
        </button>
        <nav className={`site-nav${menuOpen ? ' is-open' : ''}`} aria-label="Principal">
          <button type="button" onClick={scrollToMuseums}>Explorar museos</button>
          <a href="#como-funciona" onClick={() => setMenuOpen(false)}>Cómo funciona</a>
          <a href="#ayuda" onClick={() => setMenuOpen(false)}>Ayuda</a>
        </nav>
        <div className="header-actions">
          <button className="cart-button" type="button" aria-label="Abrir carrito"><Icon name="ticket" size={19} /><span className="cart-button__count">0</span></button>
          <button className="account-button" type="button"><Icon name="user" size={18} /><span>Mi cuenta</span></button>
        </div>
      </header>

      <main>
        <section className="hero" id="inicio">
          <div className="hero__content">
            <p className="eyebrow"><span /> Cultura para todos</p>
            <h1>Tu próxima historia <em>empieza aquí.</em></h1>
            <p className="hero__description">Encuentra museos, descubre nuevas miradas y reserva tu entrada en pocos pasos.</p>
            <form className="search-box" onSubmit={(event) => { event.preventDefault(); scrollToMuseums() }}>
              <Icon name="search" size={22} />
              <label className="sr-only" htmlFor="museum-search">Buscar museo o ciudad</label>
              <input id="museum-search" value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Busca un museo o ciudad" />
              <button type="submit">Buscar</button>
            </form>
            <ul className="hero__benefits" aria-label="Beneficios de Riku">
              <li><Icon name="check" size={17} /> Confirmación inmediata</li>
              <li><Icon name="check" size={17} /> Entradas desde S/ 0</li>
            </ul>
          </div>

          <div className="hero__visual" aria-label="Una selección de experiencias en museos">
            <div className="hero__frame hero__frame--large">
              <img src="https://images.unsplash.com/photo-1577083552431-6e5fd01aa342?auto=format&fit=crop&w=1100&q=85" alt="Sala de museo con obras de arte" />
              <div className="hero__caption"><span>Destacado</span><strong>El arte de mirar</strong></div>
            </div>
            <div className="hero__frame hero__frame--small"><img src="https://images.unsplash.com/photo-1561214115-f2f134cc4912?auto=format&fit=crop&w=700&q=85" alt="Detalle de una pieza de museo" /></div>
            <div className="hero__seal">R<br />K</div>
          </div>
        </section>

        <section className="filters-section" aria-label="Filtrar museos">
          <div className="section-container filters-section__content">
            <span className="filters-section__label">Explora por tipo</span>
            <div className="filter-list" role="group" aria-label="Tipo de museo">
              {categories.map((item) => <button className={category === item ? 'is-active' : ''} type="button" key={item} onClick={() => setCategory(item)}>{item}</button>)}
            </div>
          </div>
        </section>

        <section className="museums-section section-container" id="museos">
          <div className="section-heading">
            <div><p className="eyebrow"><span /> Para tu próxima salida</p><h2>Encuentra un museo <em>para ti.</em></h2></div>
            <button className="all-museums-button" type="button">Ver todos <Icon name="arrow-right" size={17} /></button>
          </div>
          {filteredMuseums.length > 0 ? <div className="museum-grid">{filteredMuseums.map((museum) => <MuseumCard key={museum.id} museum={museum} />)}</div> : <div className="empty-state"><Icon name="search" size={26} /><h3>No encontramos museos con esa búsqueda.</h3><p>Prueba con otra ciudad, otro nombre o cambia el filtro.</p><button type="button" onClick={() => { setQuery(''); setCategory('Todos') }}>Limpiar filtros</button></div>}
        </section>

        <section className="how-it-works" id="como-funciona">
          <div className="section-container how-it-works__grid">
            <div className="how-it-works__intro"><p className="eyebrow eyebrow--light"><span /> Simple y a tu ritmo</p><h2>Una entrada más cerca de tu próxima <em>historia.</em></h2><p>Riku simplifica la visita desde que eliges un museo hasta que muestras tu boleto.</p></div>
            <ol className="steps-list">
              <li><span>01</span><div><h3>Elige</h3><p>Explora museos y encuentra una experiencia que te inspire.</p></div></li>
              <li><span>02</span><div><h3>Reserva</h3><p>Selecciona fecha, horario y el tipo de entrada que necesitas.</p></div></li>
              <li><span>03</span><div><h3>Disfruta</h3><p>Recibe tu boleto digital y vive el museo a tu manera.</p></div></li>
            </ol>
          </div>
        </section>

        <section className="visit-callout section-container" id="ayuda"><div><p className="eyebrow"><span /> Una pausa que vale la pena</p><h2>La cultura siempre tiene algo que <em>decirte.</em></h2></div><button type="button">Conoce Riku <Icon name="arrow-right" size={18} /></button></section>
      </main>

      <footer className="site-footer"><div className="section-container site-footer__content"><a className="brand brand--footer" href="#inicio" aria-label="Riku, volver al inicio"><img src={rikuLogo} alt="Riku" /></a><p>Entradas para descubrir, aprender y volver a mirar.</p><span>© 2026 Riku</span></div></footer>
    </div>
  )
}

export default App
