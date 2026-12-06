import { CheckCircle2, AlertCircle, Info } from "lucide-react"
import {
  Toast,
  ToastClose,
  ToastDescription,
  ToastProvider,
  ToastTitle,
  ToastViewport,
} from "@/components/ui/toast"
import { TOAST_DEFAULT_DURATION, useToast } from "@/hooks/use-toast"

const icons = {
  success: <CheckCircle2 className="h-5 w-5 shrink-0 text-success" aria-hidden />,
  destructive: <AlertCircle className="h-5 w-5 shrink-0 text-destructive" aria-hidden />,
  default: <Info className="h-5 w-5 shrink-0 text-primary" aria-hidden />,
}

export function Toaster() {
  const { toasts } = useToast()

  return (
    <ToastProvider duration={TOAST_DEFAULT_DURATION}>
      {toasts.map(({ id, title, description, action, variant, ...props }) => (
        <Toast key={id} variant={variant} {...props}>
          {icons[variant ?? "default"]}
          <div className="grid min-w-0 flex-1 gap-0.5">
            {title && <ToastTitle>{title}</ToastTitle>}
            {description && <ToastDescription className="line-clamp-2">{description}</ToastDescription>}
          </div>
          {action}
          <ToastClose />
        </Toast>
      ))}
      <ToastViewport />
    </ToastProvider>
  )
}
