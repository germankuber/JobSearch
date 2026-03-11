import { Settings, Plus } from "lucide-react";
import { Button } from "@/shared/ui";

export function ConfigurationsPage() {
  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/20">
            <Settings className="h-5 w-5 text-primary" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Configuraciones</h1>
            <p className="text-sm text-muted-foreground">
              Gestiona tus configuraciones de búsqueda de LinkedIn
            </p>
          </div>
        </div>
        <Button>
          <Plus className="h-4 w-4" />
          Nueva Configuración
        </Button>
      </div>

      <div className="rounded-xl border bg-card">
        <div className="p-6">
          <p className="text-muted-foreground">
            No hay configuraciones todavía. Crea una nueva configuración para comenzar.
          </p>
        </div>
      </div>
    </div>
  );
}
