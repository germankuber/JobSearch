import * as React from "react";
import { cn } from "@/shared/lib/utils";

export interface RadioOption<T extends string = string> {
  value: T;
  label: string;
  description?: string;
  disabled?: boolean;
}

export interface RadioGroupProps<T extends string = string> {
  options: RadioOption<T>[];
  value: T | null;
  onChange: (value: T) => void;
  name?: string;
  className?: string;
  direction?: "horizontal" | "vertical";
  size?: "sm" | "md" | "lg";
  disabled?: boolean;
}

const RadioGroup = <T extends string = string>({
  options,
  value,
  onChange,
  name,
  className,
  direction = "vertical",
  size = "md",
  disabled = false,
}: RadioGroupProps<T>) => {
  const generatedId = React.useId();
  const groupName = name || generatedId;

  return (
    <div
      className={cn(
        "flex gap-3",
        direction === "vertical" ? "flex-col" : "flex-row flex-wrap",
        className
      )}
      role="radiogroup"
    >
      {options.map((option) => (
        <Radio
          key={option.value}
          checked={value === option.value}
          description={option.description}
          disabled={disabled || option.disabled}
          label={option.label}
          name={groupName}
          onChange={() => onChange(option.value)}
          size={size}
          value={option.value}
        />
      ))}
    </div>
  );
};

export interface RadioProps {
  checked: boolean;
  onChange: () => void;
  label: string;
  description?: string;
  name?: string;
  value?: string;
  disabled?: boolean;
  size?: "sm" | "md" | "lg";
  className?: string;
}

const Radio = React.forwardRef<HTMLInputElement, RadioProps>(
  (
    {
      checked,
      onChange,
      label,
      description,
      name,
      value,
      disabled = false,
      size = "md",
      className,
    },
    ref
  ) => {
    const id = React.useId();

    const sizeClasses = {
      sm: {
        outer: "h-4 w-4",
        inner: "h-2 w-2",
        text: "text-sm",
        descText: "text-xs",
      },
      md: {
        outer: "h-5 w-5",
        inner: "h-2.5 w-2.5",
        text: "text-sm",
        descText: "text-xs",
      },
      lg: {
        outer: "h-6 w-6",
        inner: "h-3 w-3",
        text: "text-base",
        descText: "text-sm",
      },
    };

    const sizes = sizeClasses[size];

    return (
      <label
        className={cn(
          "group flex cursor-pointer items-start gap-3 rounded-lg border border-transparent p-3 transition-all",
          checked
            ? "border-primary/30 bg-primary/5"
            : "hover:bg-muted/50",
          disabled && "cursor-not-allowed opacity-60",
          className
        )}
        htmlFor={id}
      >
        <div className="relative flex items-center justify-center pt-0.5">
          <input
            ref={ref}
            checked={checked}
            className="sr-only"
            disabled={disabled}
            id={id}
            name={name}
            onChange={onChange}
            type="radio"
            value={value}
          />
          <div
            className={cn(
              "flex items-center justify-center rounded-full border-2 transition-all duration-200",
              sizes.outer,
              checked
                ? "border-primary bg-primary/10"
                : "border-muted-foreground/30 bg-input group-hover:border-muted-foreground/50",
              !disabled && "group-hover:ring-2 group-hover:ring-primary/20",
              disabled && "border-muted-foreground/10 bg-muted/50"
            )}
          >
            <div
              className={cn(
                "rounded-full bg-primary transition-all duration-200",
                sizes.inner,
                checked ? "scale-100 opacity-100" : "scale-0 opacity-0"
              )}
            />
          </div>
        </div>
        <div className="flex flex-col">
          <span
            className={cn(
              "font-medium text-foreground transition-colors",
              sizes.text,
              disabled && "text-muted-foreground"
            )}
          >
            {label}
          </span>
          {description && (
            <span className={cn("text-muted-foreground", sizes.descText)}>
              {description}
            </span>
          )}
        </div>
      </label>
    );
  }
);
Radio.displayName = "Radio";

export { RadioGroup, Radio };
