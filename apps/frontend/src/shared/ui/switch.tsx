import * as React from "react";
import { cn } from "@/shared/lib/utils";

export interface SwitchProps
  extends Omit<React.ButtonHTMLAttributes<HTMLButtonElement>, "onChange"> {
  checked: boolean;
  onChange: (checked: boolean) => void;
  label?: string;
  description?: string;
}

const Switch = React.forwardRef<HTMLButtonElement, SwitchProps>(
  ({ className, checked, onChange, disabled = false, label, description, ...props }, ref) => {
    return (
      <div className="flex items-center gap-3">
        <button
          ref={ref}
          type="button"
          role="switch"
          aria-checked={checked}
          disabled={disabled}
          onClick={() => onChange(!checked)}
          className={cn(
            "relative h-6 w-11 rounded-full transition-colors duration-200 focus:outline-none focus:ring-2 focus:ring-primary/30 focus:ring-offset-2 focus:ring-offset-background",
            checked ? "bg-primary" : "bg-input",
            "border border-border",
            disabled && "cursor-not-allowed opacity-60",
            className
          )}
          {...props}
        >
          <span
            className={cn(
              "absolute top-0.5 left-0.5 h-5 w-5 transform rounded-full bg-foreground shadow-md transition-transform duration-200",
              checked ? "translate-x-5" : "translate-x-0"
            )}
          />
        </button>
        {(label || description) && (
          <div className="flex flex-col">
            {label && (
              <span className={cn("text-sm font-medium text-foreground", disabled && "text-muted-foreground")}>
                {label}
              </span>
            )}
            {description && (
              <span className="text-xs text-muted-foreground">{description}</span>
            )}
          </div>
        )}
      </div>
    );
  }
);
Switch.displayName = "Switch";

export { Switch };
