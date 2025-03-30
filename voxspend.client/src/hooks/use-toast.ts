import * as React from "react"
import { create } from "zustand"

import type {
  ToastActionElement,
  ToastProps,
} from "@/components/ui/toast"

const TOAST_LIMIT = 1
const TOAST_REMOVE_DELAY = 3000 // 3 seconds

export type ToasterToast = ToastProps & {
  id: string
  title?: React.ReactNode
  description?: React.ReactNode
  action?: ToastActionElement
}

interface ToastStore {
  toasts: ToasterToast[]
  addToast: (toast: Omit<ToasterToast, "id">) => void
  dismissToast: (toastId?: string) => void
}

const useToastStore = create<ToastStore>((set) => ({
  toasts: [],
  addToast: (props) => {
    set((state) => {
      const id = Math.random().toString(36).slice(2, 9)
      const newToast = {
        ...props,
        id,
        open: true,
        onOpenChange: (open: boolean) => {
          if (!open) {
            setTimeout(() => {
              set((state) => ({
                toasts: state.toasts.filter((t) => t.id !== id)
              }))
            }, 100)
          }
        },
      }

      setTimeout(() => {
        set((state) => ({
          toasts: state.toasts.filter((t) => t.id !== id)
        }))
      }, TOAST_REMOVE_DELAY)

      return {
        toasts: [newToast, ...state.toasts].slice(0, TOAST_LIMIT)
      }
    })
  },
  dismissToast: (toastId?: string) =>
    set((state) => ({
      toasts: state.toasts.map((toast) =>
        toast.id === toastId || toastId === undefined
          ? { ...toast, open: false }
          : toast
      ),
    })),
}))

const useToast = () => {
  const store = useToastStore()

  return {
    toasts: store.toasts,
    toast: store.addToast,
    dismiss: store.dismissToast,
  }
}

export { useToast }
