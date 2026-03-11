import { Menu } from "lucide-react";
import { Button } from "@/shared/ui";

interface HeaderProps {
  onMenuClick: () => void;
  title?: string;
}

export function Header({ onMenuClick, title }: HeaderProps) {
  return (
    <header className="sticky top-0 z-30 flex h-16 items-center gap-4 border-b border-border bg-background px-6">
      <Button
        variant="ghost"
        size="icon"
        onClick={onMenuClick}
        className="lg:hidden"
      >
        <Menu className="h-5 w-5" />
      </Button>

      {title && (
        <h1 className="text-xl font-semibold text-foreground">{title}</h1>
      )}

      <div className="ml-auto flex items-center gap-4">
        {/* Future: notifications, user menu, etc. */}
      </div>
    </header>
  );
}
