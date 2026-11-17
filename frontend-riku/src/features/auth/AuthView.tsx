import { useEffect, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import image1 from '../../assets/imagen1.jpg'
import image2 from '../../assets/imagen2.jpg'
import image3 from '../../assets/imagen3.jpg'
import image4 from '../../assets/imagen4.jpg'
import image5 from '../../assets/imagen5.jpg'
import image6 from '../../assets/imagen6.jpg'
import image7 from '../../assets/imagen7.jpg'
import image8 from '../../assets/imagen8.jpg'
import image9 from '../../assets/imagen9.webp'
import rikuLogo from '../../assets/riku-logo-concept.png'

const slides = [image1, image2, image3, image4, image5, image6, image7, image8, image9]
const message = 'Un viaje con arte y cultura'

type Props = { mode: 'login' | 'register'; onAccess: (role: 'Visitante' | 'Administrador') => void }

export function AuthView({ mode, onAccess }: Props) {
  const navigate = useNavigate()
  const [slide, setSlide] = useState(0)
  const [typed, setTyped] = useState('')
  useEffect(() => { const carousel = window.setInterval(() => setSlide((value) => (value + 1) % slides.length), 4500); return () => window.clearInterval(carousel) }, [])
  useEffect(() => { let index = 0; const typing = window.setInterval(() => { index += 1; setTyped(message.slice(0, index)); if (index === message.length) window.clearInterval(typing) }, 75); return () => window.clearInterval(typing) }, [])
  const enter = (role: 'Visitante' | 'Administrador') => { onAccess(role); navigate(role === 'Administrador' ? '/admin' : '/inicio') }
  const submit = (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); enter('Visitante') }
  return <main className="min-h-screen bg-stone-50 lg:grid lg:grid-cols-2"><section className="flex min-h-screen items-center justify-center px-5 py-10 sm:px-10"><div className="w-full max-w-md"><img alt="Riku" className="h-12 w-auto object-contain" src={rikuLogo} /><p className="mt-10 text-xs font-bold uppercase tracking-[.2em] text-terracotta">Cultura al alcance de todos</p><h1 aria-label={message} className="mt-3 min-h-24 font-display text-5xl leading-[.95] text-emerald-950 sm:text-6xl">{typed}<span aria-hidden="true" className="ml-1 inline-block h-10 w-0.5 animate-pulse bg-terracotta align-middle" /></h1><p className="mt-5 text-sm leading-6 text-stone-500">{mode === 'login' ? 'Ingresa para gestionar tus visitas y entradas.' : 'Crea tu cuenta y comienza a descubrir nuevas historias.'}</p><form className="mt-8 space-y-4" onSubmit={submit}>{mode === 'register' ? <div className="grid gap-4 sm:grid-cols-2"><AuthField label="Nombres" placeholder="Valeria" /><AuthField label="Apellido paterno" placeholder="Torres" /><AuthField label="Apellido materno" placeholder="Salazar" /></div> : null}<AuthField label="Correo electrónico" placeholder="tu@correo.pe" type="email" /><AuthField label="Contraseña" placeholder="••••••••" type="password" /><button className="w-full rounded-full bg-emerald-950 px-5 py-3.5 text-sm font-bold text-white transition hover:bg-emerald-800" type="submit">{mode === 'login' ? 'Ingresar a Riku' : 'Crear cuenta'}</button></form><p className="mt-5 text-center text-sm text-stone-500">{mode === 'login' ? <>¿Aún no tienes cuenta? <Link className="font-bold text-terracotta hover:underline" to="/registro">Crear cuenta</Link></> : <>¿Ya tienes una cuenta? <Link className="font-bold text-terracotta hover:underline" to="/login">Iniciar sesión</Link></>}</p><div className="mt-8 border-t border-stone-200 pt-5"><p className="text-center text-xs font-bold uppercase tracking-wider text-stone-400">Atajos de demostración</p><div className="mt-3 flex gap-3"><button className="flex-1 rounded-full border border-stone-300 px-3 py-2.5 text-xs font-bold text-emerald-950 hover:bg-white" onClick={() => enter('Visitante')} type="button">Vista cliente</button><button className="flex-1 rounded-full border border-stone-300 px-3 py-2.5 text-xs font-bold text-emerald-950 hover:bg-white" onClick={() => enter('Administrador')} type="button">Vista admin</button></div></div></div></section><section className="relative hidden overflow-hidden bg-emerald-950 lg:block">{slides.map((image, index) => <img alt="Experiencia cultural en Riku" className={`absolute inset-0 h-full w-full object-cover transition-opacity duration-1000 ${index === slide ? 'opacity-80' : 'opacity-0'}`} key={image} src={image} />)}<div className="absolute inset-0 bg-gradient-to-t from-emerald-950 via-emerald-950/25 to-transparent" /><div className="absolute bottom-12 left-12 right-12 text-white"><span className="rounded-full border border-white/30 px-3 py-1 text-xs font-bold uppercase tracking-wider">Riku experiencias</span><p className="mt-5 max-w-md font-display text-5xl leading-none">Encuentra tu próxima mirada.</p><div className="mt-8 flex gap-2">{slides.map((image, index) => <button aria-label={`Ver imagen ${index + 1}`} className={`h-1.5 rounded-full transition-all ${index === slide ? 'w-8 bg-amber-300' : 'w-3 bg-white/50'}`} key={image} onClick={() => setSlide(index)} type="button" />)}</div></div></section></main>
}

function AuthField({ label, type = 'text', placeholder }: { label: string; type?: string; placeholder: string }) { return <label className="grid gap-2 text-sm font-bold text-stone-700">{label}<input className="rounded-xl border border-stone-200 bg-white px-4 py-3 font-normal outline-none transition focus:border-emerald-900" placeholder={placeholder} required type={type} /></label> }
