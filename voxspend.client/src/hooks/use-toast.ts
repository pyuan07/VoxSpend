import * as React from "react"
import { create } from "zustand"

import type {
  ToastActionElement,
  ToastProps,
} from "@/components/ui/toast"

/** At most this many toasts are on screen; the oldest goes first. */
export const TOAST_LIMIT = 3
/** How long a toast stays when the caller gives no `duration` (Radix pauses it while hovered or focused). */
export const TOAST_DEFAULT_DURATION = 4000
/** Time the closing animation gets before the toast leaves the DOM. */
export const TOAST_EXIT_MS = 300

export type ToasterToast = ToastProps & {
  id: string
  title?: React.ReactNode
  description?: React.ReactNode
  action?: ToastActionElement
}

export type ToastInput = Omit<ToasterToast, "id">

interface ToastStore {
  toasts: ToasterToast[]
  addToast: (toast: ToastInput) => string
  dismissToast: (toastId?: string) => void
}

let counter = 0
const nextId = () => {
  counter = (counter + 1) % Number.MAX_SAFE_INTEGER
  return `t${counter}`
}

/**
 * Toast queue. Radix closes each toast after its own `duration` (so an Undo toast stays for its whole
 * undo window) and calls onOpenChange(false); the toast is then kept for TOAST_EXIT_MS so it can
 * animate out, and removed.
 */
export const useToastStore = create<ToastStore>((set, get) => {
  const remove = (id: string) =>
    set((state) => ({ toasts: state.toasts.filter((t) => t.id !== id) }))

  const close = (id: string) => {
    set((state) => ({
      toasts: state.toasts.map((t) => (t.id === id ? { ...t, open: false } : t)),
    }))
    setTimeout(() => remove(id), TOAST_EXIT_MS)
  }

  return {
    toasts: [],
    addToast: (props) => {
      const id = nextId()
      const toast: ToasterToast = {
        duration: TOAST_DEFAULT_DURATION,
        ...props,
        id,
        open: true,
        onOpenChange: (open: boolean) => {
          props.onOpenChange?.(open)
          if (!open) close(id)
        },
      }
      // Keep only the newest TOAST_LIMIT that are still open; closing ones finish their animation.
      const open = get().toasts.filter((t) => t.open !== false)
      const overflow = open.slice(0, Math.max(0, open.length - TOAST_LIMIT + 1))
      set((state) => ({ toasts: [...state.toasts, toast] }))
      overflow.forEach((t) => close(t.id))
      return id
    },
    dismissToast: (toastId?: string) => {
      get()
        .toasts.filter((t) => toastId === undefined || t.id === toastId)
        .forEach((t) => close(t.id))
    },
  }
})

const useToast = () => {
  const toasts = useToastStore((s) => s.toasts)
  const toast = useToastStore((s) => s.addToast)
  const dismiss = useToastStore((s) => s.dismissToast)
  return { toasts, toast, dismiss }
}

export { useToast }
