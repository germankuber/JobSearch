import { AlertTriangle, Info, Trash2, Play } from "lucide-react";
import { Button } from "./button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "./dialog";

export type ConfirmDialogVariant = "default" | "danger" | "success" | "info";

export interface ConfirmDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  description: string;
  confirmLabel?: string;
  cancelLabel?: string;
  variant?: ConfirmDialogVariant;
  onConfirm: () => void | Promise<void>;
  loading?: boolean;
}

const variantStyles: Record<
  ConfirmDialogVariant,
  {
    icon: React.ElementType;
    iconClassName: string;
    buttonVariant: "default" | "destructive" | "outline" | "secondary" | "ghost" | "link";
    buttonClassName?: string;
  }
> = {
  default: {
    icon: Info,
    iconClassName: "text-blue-500",
    buttonVariant: "default",
  },
  danger: {
    icon: Trash2,
    iconClassName: "text-destructive",
    buttonVariant: "destructive",
  },
  success: {
    icon: Play,
    iconClassName: "text-green-500",
    buttonVariant: "default",
    buttonClassName: "bg-green-600 hover:bg-green-700",
  },
  info: {
    icon: AlertTriangle,
    iconClassName: "text-yellow-500",
    buttonVariant: "default",
  },
};

export function ConfirmDialog({
  open,
  onOpenChange,
  title,
  description,
  confirmLabel = "Confirmar",
  cancelLabel = "Cancelar",
  variant = "default",
  onConfirm,
  loading = false,
}: ConfirmDialogProps) {
  const { icon: Icon, iconClassName, buttonVariant, buttonClassName } = variantStyles[variant];

  const handleConfirm = async () => {
    await onConfirm();
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-[425px]">
        <DialogHeader>
          <div className="flex items-center gap-3">
            <div className={`flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-muted ${iconClassName}`}>
              <Icon className="h-5 w-5" />
            </div>
            <DialogTitle>{title}</DialogTitle>
          </div>
          <DialogDescription className="pt-2">{description}</DialogDescription>
        </DialogHeader>
        <DialogFooter className="gap-2 sm:gap-0">
          <Button variant="outline" onClick={() => onOpenChange(false)} disabled={loading}>
            {cancelLabel}
          </Button>
          <Button
            variant={buttonVariant}
            className={buttonClassName}
            onClick={handleConfirm}
            disabled={loading}
          >
            {loading ? "Procesando..." : confirmLabel}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
