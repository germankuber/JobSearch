import { Home } from "lucide-react";

export function DashboardPage() {
  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-3">
        <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/20">
          <Home className="h-5 w-5 text-primary" />
        </div>
        <div>
          <h1 className="text-2xl font-bold">Dashboard</h1>
          <p className="text-sm text-muted-foreground">
            Bienvenido a JobSearch
          </p>
        </div>
      </div>

      <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
        <div className="rounded-xl border bg-card p-6">
          <h3 className="font-semibold">Providers</h3>
          <p className="text-sm text-muted-foreground">
            Gestiona tus providers de búsqueda
          </p>
        </div>
        <div className="rounded-xl border bg-card p-6">
          <h3 className="font-semibold">Configuraciones</h3>
          <p className="text-sm text-muted-foreground">
            Configura tus búsquedas de LinkedIn
          </p>
        </div>
        <div className="rounded-xl border bg-card p-6">
          <h3 className="font-semibold">Búsquedas</h3>
          <p className="text-sm text-muted-foreground">
            Historial de búsquedas realizadas
          </p>
        </div>
      </div>
    </div>
  );
}
