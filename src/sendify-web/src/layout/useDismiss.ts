import { useEffect, useRef, type RefObject } from 'react'

export function useDismiss(
  open: boolean,
  rootRef: RefObject<HTMLElement | null>,
  close: () => void,
): void {
  const closeRef = useRef(close)

  useEffect(() => {
    closeRef.current = close
  })

  useEffect(() => {
    if (!open) {
      return undefined
    }

    function onPointer(event: PointerEvent) {
      const target = event.target
      if (!(target instanceof Node) || !rootRef.current?.contains(target)) {
        closeRef.current()
      }
    }

    function onKey(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        closeRef.current()
      }
    }

    document.addEventListener('pointerdown', onPointer)
    document.addEventListener('keydown', onKey)
    return () => {
      document.removeEventListener('pointerdown', onPointer)
      document.removeEventListener('keydown', onKey)
    }
  }, [open, rootRef])
}
