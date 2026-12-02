import { Icon } from './Icon'

export function Toast({ message, onClose }: { message: string | null; onClose: () => void }) {
  if (!message) return null
  return <div aria-label="Notificación" aria-live="polite" className="fixed right-4 top-4 z-100 flex max-w-sm items-start gap-3 rounded-2xl bg-emerald-950 px-4 py-3 text-sm text-white shadow-2xl sm:right-5 sm:top-5"><span className="mt-0.5 rounded-full bg-emerald-700 p-1"><Icon name="check" size={14} /></span><p className="flex-1 leading-5">{message}</p><button aria-label="Cerrar aviso" className="text-white/70 hover:text-white" onClick={onClose} type="button"><Icon name="x" size={17} /></button></div>
}
