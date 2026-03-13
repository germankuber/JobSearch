import { Moon, Sun } from "lucide-react";
import { useTheme } from "@/shared/contexts";

export function ThemeToggle() {
  const { theme, toggleTheme } = useTheme();
  const isDark = theme === "dark";

  return (
    <div className="flex items-center gap-2">
      <Sun className={`h-4 w-4 ${isDark ? "text-muted-foreground" : "text-primary"}`} />
      <button
        role="switch"
        aria-checked={isDark}
        onClick={toggleTheme}
        className={`
          relative inline-flex h-6 w-11 items-center rounded-full transition-colors
          ${isDark ? "bg-primary" : "bg-muted"}
        `}
      >
        <span
          className={`
            inline-block h-4 w-4 transform rounded-full bg-white shadow-sm transition-transform
            ${isDark ? "translate-x-6" : "translate-x-1"}
          `}
        />
      </button>
      <Moon className={`h-4 w-4 ${isDark ? "text-primary" : "text-muted-foreground"}`} />
    </div>
  );
}
