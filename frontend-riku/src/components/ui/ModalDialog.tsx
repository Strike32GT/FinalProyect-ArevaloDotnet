import { useEffect, useId, useRef, type MouseEvent, type ReactNode } from 'react'
import { Icon } from './Icon'

type Props = {
  title: string
  children: ReactNode
  onClose: () => void
  closeLabel?: string
  size?: 'default' | 'compact'
}

export function ModalDialog({ title, children, onClose, closeLabel = 'Cerrar ventana', size = 'default' }: Props) {
  const dialogRef = useRef<HTMLDialogElement>(null)
  const titleId = useId()

  useEffect(() => {
    const dialog = dialogRef.current
    if (!dialog?.open) dialog?.showModal()
  }, [])

  const dismissOnBackdrop = (event: MouseEvent<HTMLDialogElement>) => {
    if ('closedBy' in HTMLDialogElement.prototype) return
    const dialog = event.currentTarget
    const bounds = dialog.getBoundingClientRect()
    const clickedInside = bounds.left <= event.clientX && event.clientX <= bounds.right && bounds.top <= event.clientY && event.clientY <= bounds.bottom
    if (!clickedInside) dialog.close()
  }

  return <dialog aria-labelledby={titleId} className={'riku-modal ' + (size === 'compact' ? 'max-w-md' : 'max-w-2xl')} closedby="any" onClick={dismissOnBackdrop} onClose={onClose} ref={dialogRef}>
    <div className="max-h-[90vh] overflow-y-auto rounded-3xl border border-stone-200 bg-white p-6 shadow-2xl sm:p-8">
      <div className="mb-6 flex items-start justify-between gap-4"><h1 className="font-display text-3xl text-emerald-950" id={titleId}>{title}</h1><button aria-label={closeLabel} className="rounded-full border border-stone-200 p-2 text-stone-500 hover:bg-stone-50" onClick={() => dialogRef.current?.close()} type="button"><Icon name="x" /></button></div>
      {children}
    </div>
  </dialog>
}
