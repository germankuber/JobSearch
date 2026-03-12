import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { Settings, Plus, Loader2, Play, HelpCircle, Activity, Pencil } from "lucide-react";
import {
  Button,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/shared/ui";
import { apiClient, ConfigurationDto } from "@/shared/api";

export function ConfigurationsPage() {
  const navigate = useNavigate();
  const [configurations, setConfigurations] = useState<ConfigurationDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [executingId, setExecutingId] = useState<string | null>(null);

  const handleExecute = async (id: string) => {
    setExecutingId(id);
    try {
      const response = await apiClient.executeConfiguration(id);
      if (response.success && response.processId) {
        // Navigate to the appropriate stream page based on provider type
        const config = configurations.find((c) => c.id === id);
        const streamPath = config?.providerName === "LinkedInFeed"
          ? `/processes/${response.processId}/stream-feed`
          : `/processes/${response.processId}/stream`;
        navigate(streamPath);
      } else {
        setError(response.error || "Error al ejecutar la configuracion");
      }
    } catch (err) {
      setError("Error al ejecutar la configuracion");
      console.error(err);
    } finally {
      setExecutingId(null);
    }
  };

  useEffect(() => {
    const fetchConfigurations = async () => {
      try {
        const response = await apiClient.getAllConfigurations();
        setConfigurations(response.configurations || []);
      } catch (err) {
        setError("Error al cargar las configuraciones");
        console.error(err);
      } finally {
        setLoading(false);
      }
    };

    fetchConfigurations();
  }, []);

  const formatDate = (date: Date | undefined) => {
    if (!date) return "-";
    return new Intl.DateTimeFormat("es-AR", {
      dateStyle: "medium",
      timeStyle: "short",
    }).format(date);
  };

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
              Gestiona tus configuraciones de búsqueda
            </p>
          </div>
        </div>
        <Button onClick={() => navigate("/configurations/new")}>
          <Plus className="h-4 w-4" />
          Nueva Configuración
        </Button>
      </div>

      {loading && (
        <div className="flex items-center justify-center py-12">
          <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
        </div>
      )}

      {error && (
        <div className="rounded-xl border border-destructive bg-destructive/10 p-6">
          <p className="text-destructive">{error}</p>
        </div>
      )}

      {!loading && !error && configurations.length === 0 && (
        <div className="rounded-xl border bg-card p-6 text-center">
          <p className="text-muted-foreground">
            No hay configuraciones todavía. Crea una nueva configuración para
            comenzar.
          </p>
        </div>
      )}

      {!loading && !error && configurations.length > 0 && (
        <div className="rounded-xl border bg-card">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Nombre</TableHead>
                <TableHead>Descripción</TableHead>
                <TableHead>Proveedor</TableHead>
                <TableHead className="text-center">Procesos</TableHead>
                <TableHead className="text-center">Aplicaciones</TableHead>
                <TableHead>Preguntas</TableHead>
                <TableHead>Creado</TableHead>
                <TableHead className="w-[200px] text-center">Acciones</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {configurations.map((config) => (
                <TableRow key={config.id}>
                  <TableCell className="font-medium">{config.name}</TableCell>
                  <TableCell className="text-muted-foreground">
                    {config.description || "-"}
                  </TableCell>
                  <TableCell>
                    <span className="inline-flex items-center rounded-full bg-primary/10 px-2.5 py-0.5 text-xs font-medium text-primary">
                      {config.providerName}
                    </span>
                  </TableCell>
                  <TableCell className="text-center">
                    <span className="font-medium">{config.processCount ?? 0}</span>
                  </TableCell>
                  <TableCell className="text-center">
                    <span className="font-medium">{config.totalApplicationsCount ?? 0}</span>
                  </TableCell>
                  <TableCell>
                    {(config.pendingQuestionsCount ?? 0) > 0 ? (
                      <span className="inline-flex items-center rounded-full bg-orange-500/10 px-2.5 py-0.5 text-xs font-medium text-orange-500">
                        {config.pendingQuestionsCount} pendientes
                      </span>
                    ) : (
                      <span className="text-muted-foreground">-</span>
                    )}
                  </TableCell>
                  <TableCell className="text-muted-foreground">
                    {formatDate(config.createdAt)}
                  </TableCell>
                  <TableCell className="text-center">
                    <div className="flex justify-center gap-1">
                      <Button
                        variant="ghost"
                        size="icon"
                        onClick={() => navigate(`/configurations/${config.id}/edit`)}
                        title="Editar"
                      >
                        <Pencil className="h-4 w-4" />
                      </Button>
                      <Button
                        variant="ghost"
                        size="icon"
                        onClick={() => {
                          let path = `/configurations/${config.id}/processes/linkedin`;
                          if (config.providerName === "LinkedInFeed") {
                            path = `/configurations/${config.id}/processes/linkedin-feed`;
                          } else if (config.providerName === "RemoteYeah") {
                            path = `/configurations/${config.id}/processes/remoteyeah`;
                          }
                          navigate(path);
                        }}
                        title="Ver procesos"
                      >
                        <Activity className="h-4 w-4" />
                      </Button>
                      <Button
                        variant="ghost"
                        size="icon"
                        onClick={() => navigate(`/configurations/${config.id}/questions`)}
                        title="Ver preguntas"
                      >
                        <HelpCircle className="h-4 w-4" />
                      </Button>
                      <Button
                        variant="ghost"
                        size="icon"
                        onClick={() => handleExecute(config.id!)}
                        disabled={executingId === config.id}
                        title="Ejecutar"
                      >
                        {executingId === config.id ? (
                          <Loader2 className="h-4 w-4 animate-spin" />
                        ) : (
                          <Play className="h-4 w-4" />
                        )}
                      </Button>
                    </div>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      )}
    </div>
  );
}
