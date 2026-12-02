import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { getGoogleConfiguration } from '../../api/riku-api'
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
type Props = { mode: 'login' | 'register'; onAccess: (data: { email: string; password: string; firstName?: string; lastName?: string }) => Promise<'Visitante' | 'Administrador'>; onGoogleAccess: (credential: string) => Promise<'Visitante' | 'Administrador'> }

type GoogleCredentialResponse = { credential: string }
type GoogleIdentityApi = { accounts: { id: { initialize: (settings: { client_id: string; callback: (response: GoogleCredentialResponse) => void }) => void; renderButton: (element: HTMLElement, options: { theme: 'outline'; size: 'large'; text: 'continue_with'; width: number }) => void } } }

declare global { interface Window { google?: GoogleIdentityApi } }

let googleScript: Promise<void> | undefined

export function AuthView({ mode, onAccess, onGoogleAccess }: Props) {
  const navigate = useNavigate()
  const [slide, setSlide] = useState(0)
  const [typed, setTyped] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const message = mode === 'login' ? 'Un viaje con arte y cultura' : 'Una emoción con cultura y aprendizaje'
  useEffect(() => { const carousel = window.setInterval(() => setSlide((value) => (value + 1) % slides.length), 4500); return () => window.clearInterval(carousel) }, [])
  useEffect(() => { let index = 0; const typing = window.setInterval(() => { index += 1; setTyped(message.slice(0, index)); if (index === message.length) window.clearInterval(typing) }, 75); return () => window.clearInterval(typing) }, [message])
  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    setError(null)
    setSubmitting(true)
    const values = new FormData(event.currentTarget)
    const firstName = String(values.get('firstName') ?? '')
    const lastName = String(values.get('lastName') ?? '')
    try {
      const role = await onAccess({ email: String(values.get('email')), password: String(values.get('password')), ...(mode === 'register' ? { firstName, lastName } : {}) })
      navigate(role === 'Administrador' ? '/admin' : '/inicio')
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'No se pudo iniciar sesión.')
    } finally {
      setSubmitting(false)
    }
  }
  const googleAccess = useCallback(async (credential: string) => {
    setError(null)
    setSubmitting(true)
    try {
      const role = await onGoogleAccess(credential)
      navigate(role === 'Administrador' ? '/admin' : '/inicio')
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'No se pudo iniciar sesión con Google.')
    } finally {
      setSubmitting(false)
    }
  }, [navigate, onGoogleAccess])
  return <main className="min-h-[100dvh] bg-stone-50 lg:grid lg:grid-cols-2"><section className="flex min-h-[100dvh] items-center justify-center px-5 py-5 sm:px-10 sm:py-7"><div className="w-full max-w-md"><img alt="Riku" className="h-11 w-auto object-contain" src={rikuLogo} /><p className="mt-6 text-xs font-bold uppercase tracking-[.2em] text-terracotta">{mode === 'login' ? 'Viaje y cultura' : 'Cultura y aprendizaje'}</p><h1 aria-label={message} className="mt-3 min-h-20 font-display text-5xl leading-[.95] text-emerald-950 sm:text-6xl">{typed}<span aria-hidden="true" className="ml-1 inline-block h-10 w-0.5 animate-pulse bg-terracotta align-middle" /></h1><form className="mt-6 space-y-3.5" onSubmit={submit}>{mode === 'register' ? <div className="grid gap-3.5 sm:grid-cols-2"><AuthField label="Nombres" name="firstName" placeholder="Nombre completo" /><AuthField label="Apellidos" name="lastName" placeholder="Apellidos" /></div> : null}<AuthField label="Correo electrónico" name="email" placeholder="tu@correo.pe" type="email" /><AuthField autoComplete={mode === 'register' ? 'new-password' : 'current-password'} label="Contraseña" name="password" placeholder="••••••••" type="password" /><button className="w-full rounded-full bg-emerald-950 px-5 py-3.5 text-sm font-bold text-white transition hover:bg-emerald-800 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-emerald-900 disabled:opacity-60" disabled={submitting} type="submit">{submitting ? 'Conectando…' : mode === 'login' ? 'Ingresar a Riku' : 'Crear cuenta'}</button>{error ? <p aria-live="polite" className="rounded-xl bg-red-50 p-3 text-sm text-red-800" role="alert">{error}</p> : null}</form><div className="my-4 flex items-center gap-3" aria-hidden="true"><span className="h-px flex-1 bg-stone-200" /><span className="text-xs font-medium text-stone-400">o</span><span className="h-px flex-1 bg-stone-200" /></div><GoogleAccess onAccess={googleAccess} onError={setError} /><p className="mt-4 text-center text-sm text-stone-500">{mode === 'login' ? <>¿Aún no tienes cuenta? <Link className="font-bold text-terracotta hover:underline" to="/registro">Crear cuenta</Link></> : <>¿Ya tienes una cuenta? <Link className="font-bold text-terracotta hover:underline" to="/login">Iniciar sesión</Link></>}</p></div></section><section className="relative hidden overflow-hidden bg-emerald-950 lg:block">{slides.map((image, index) => <img alt="Experiencia cultural en Riku" className={'absolute inset-0 h-full w-full object-cover transition-opacity duration-1000 ' + (index === slide ? 'opacity-80' : 'opacity-0')} key={image} src={image} />)}<div className="absolute inset-0 bg-gradient-to-t from-emerald-950 via-emerald-950/25 to-transparent" /><div className="absolute bottom-12 left-12 right-12 text-white"><span className="rounded-full border border-white/30 px-3 py-1 text-xs font-bold uppercase tracking-wider">Riku experiencias</span><p className="mt-5 max-w-md font-display text-5xl leading-none">Encuentra tu próxima mirada.</p><div className="mt-8 flex gap-2">{slides.map((image, index) => <button aria-label={'Ver imagen ' + (index + 1)} className={'h-1.5 rounded-full transition-all ' + (index === slide ? 'w-8 bg-amber-300' : 'w-3 bg-white/50')} key={image} onClick={() => setSlide(index)} type="button">{index === slide ? <span className="sr-only">Imagen actual</span> : null}</button>)}</div></div></section></main>
}

function GoogleAccess({ onAccess, onError }: { onAccess: (credential: string) => Promise<void>; onError: (message: string) => void }) {
  const host = useRef<HTMLDivElement>(null)
  useEffect(() => {
    let active = true
    void (async () => {
      try {
        const { clientId } = await getGoogleConfiguration()
        await loadGoogleIdentityService()
        if (!active || !host.current || !window.google) return
        window.google.accounts.id.initialize({ client_id: clientId, callback: ({ credential }) => { void onAccess(credential) } })
        host.current.replaceChildren()
        window.google.accounts.id.renderButton(host.current, { theme: 'outline', size: 'large', text: 'continue_with', width: host.current.clientWidth })
      } catch (cause) {
        if (active) onError(cause instanceof Error ? cause.message : 'No se pudo cargar el acceso con Google.')
      }
    })()
    return () => { active = false }
  }, [onAccess, onError])
  return <div aria-label="Acceso con Google" className="min-h-11 overflow-hidden rounded-full" ref={host} />
}

function loadGoogleIdentityService() {
  if (window.google) return Promise.resolve()
  googleScript ??= new Promise((resolve, reject) => {
    const script = document.createElement('script')
    script.src = 'https://accounts.google.com/gsi/client'
    script.async = true
    script.onload = () => resolve()
    script.onerror = () => reject(new Error('No se pudo cargar Google Identity Services.'))
    document.head.append(script)
  })
  return googleScript
}

function AuthField({ label, type = 'text', placeholder, name, autoComplete }: { label: string; name: string; type?: string; placeholder: string; autoComplete?: string }) { return <label className="grid gap-2 text-sm font-bold text-stone-700">{label}<input autoCapitalize={name === 'email' ? 'none' : undefined} autoComplete={autoComplete ?? (name === 'email' ? 'username' : name === 'firstName' ? 'given-name' : name === 'lastName' ? 'family-name' : 'name')} autoCorrect={name === 'email' ? 'off' : undefined} className="rounded-xl border border-stone-200 bg-white px-4 py-3 font-normal outline-none transition focus:border-emerald-900 focus-visible:ring-2 focus-visible:ring-emerald-900/30" name={name} placeholder={placeholder} required spellCheck={name === 'email' ? false : undefined} type={type} /></label> }
