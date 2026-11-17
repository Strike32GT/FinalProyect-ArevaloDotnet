import { Icon } from './Icon'

export function Toast({ message, onClose }: { message: string | null; onClose: () => void }) {
  if (!message) return null
  return <div aria-live="polite" className="fixed bottom-5 right-5 z-100 flex max-w-sm items-start gap-3 rounded-2xl bg-emerald-950 px-4 py-3 text-sm text-white shadow-2xl"><span className="mt-0.5 rounded-full bg-emerald-700 p-1"><Icon name="check" size={14} /></span><p className="flex-1 leading-5">{message}</p><button aria-label="Cerrar aviso" className="text-white/70 hover:text-white" onClick={onClose} type="button"><Icon name="x" size={17} /></button></div>
}
