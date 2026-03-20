import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { Bell, Plus, Loader2, CheckCircle, Circle, Briefcase, Clock, Filter, Pencil, Eye } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, JobAlertConfigurationDto } from "@/shared/api";

export function JobAlertsPage() {
  const navigate = useNavigate();
  const [configurations, setConfigurations] = useState<JobAlertConfigurationDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const fetchConfigurations = async () => {
    try {
      const response = await apiClient.getAllJobAlertConfigurations();
      setConfigurations(response.configurations || []);
    } catch (err) {
      setError("Error al cargar las configuraciones");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchConfigurations();
  }, []);

  const formatDate = (date: Date | undefined) => {
    if (!date) return "-";
    return new Date(date).toLocaleDateString("es-AR", {
      day: "2-digit",
      month: "short",
      year: "numeric",
    });
  };

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-yellow-500/20">
            <Bell className="h-5 w-5 text-yellow-500" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Alertas de Trabajo</h1>
            <p className="text-sm text-muted-foreground">
              Configura alertas automaticas para ofertas de trabajo
            </p>
          </div>
        </div>
        <Button onClick={() => navigate("/configurations/new/job-alerts")}>
          <Plus className="h-4 w-4" />
          Nueva Alerta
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
            No hay alertas configuradas todavia. Crea una nueva para comenzar.
          </p>
        </div>
      )}

      {!loading && !error && configurations.length > 0 && (
        <div className="grid gap-4">
          {configurations.map((config) => (
            <div
              key={config.id}
              className="rounded-xl border bg-card p-4 hover:border-primary/50 transition-colors"
            >
              <div className="flex items-start justify-between">
                <div className="flex-1">
                  <div className="flex items-center gap-2">
                    <h3 className="font-semibold">{config.name}</h3>
                    {config.isActive ? (
                      <span className="inline-flex items-center gap-1 rounded-full bg-green-500/20 px-2 py-0.5 text-xs text-green-600">
                        <CheckCircle className="h-3 w-3" />
                        Activa
                      </span>
                    ) : (
                      <span className="inline-flex items-center gap-1 rounded-full bg-gray-500/20 px-2 py-0.5 text-xs text-gray-600">
                        <Circle className="h-3 w-3" />
                        Inactiva
                      </span>
                    )}
                  </div>
                  {config.description && (
                    <p className="mt-1 text-sm text-muted-foreground line-clamp-2">
                      {config.description}
                    </p>
                  )}

                  {/* Stats */}
                  <div className="mt-3 flex items-center gap-4 text-sm text-muted-foreground">
                    <div className="flex items-center gap-1">
                      <Briefcase className="h-4 w-4" />
                      <span>{config.totalJobOffers ?? 0} ofertas totales</span>
                    </div>
                    <div className="flex items-center gap-1 text-green-600">
                      <CheckCircle className="h-4 w-4" />
                      <span>{config.matchedJobOffers ?? 0} coincidencias</span>
                    </div>
                    {(config.pendingJobOffers ?? 0) > 0 && (
                      <div className="flex items-center gap-1 text-orange-500">
                        <Clock className="h-4 w-4" />
                        <span>{config.pendingJobOffers} pendientes</span>
                      </div>
                    )}
                  </div>

                  {/* Providers & Keywords */}
                  <div className="mt-3 flex flex-wrap gap-2">
                    {config.providerNames?.map((provider) => (
                      <span
                        key={provider}
                        className="inline-flex items-center rounded-full bg-blue-500/20 px-2 py-0.5 text-xs text-blue-600"
                      >
                        {provider}
                      </span>
                    ))}
                    {config.scoreThreshold !== undefined && config.scoreThreshold > 0 && (
                      <span className="inline-flex items-center gap-1 rounded-full bg-purple-500/20 px-2 py-0.5 text-xs text-purple-600">
                        <Filter className="h-3 w-3" />
                        {config.scoreThreshold}% min
                      </span>
                    )}
                  </div>

                  {/* Keywords preview */}
                  {((config.includeKeywords?.length ?? 0) > 0 || (config.excludeKeywords?.length ?? 0) > 0) && (
                    <div className="mt-2 flex flex-wrap gap-1">
                      {config.includeKeywords?.slice(0, 3).map((kw) => (
                        <span
                          key={kw}
                          className="inline-flex items-center rounded-full bg-green-500/10 px-2 py-0.5 text-xs text-green-600"
                        >
                          +{kw}
                        </span>
                      ))}
                      {(config.includeKeywords?.length ?? 0) > 3 && (
                        <span className="text-xs text-muted-foreground">
                          +{(config.includeKeywords?.length ?? 0) - 3} mas
                        </span>
                      )}
                      {config.excludeKeywords?.slice(0, 2).map((kw) => (
                        <span
                          key={kw}
                          className="inline-flex items-center rounded-full bg-red-500/10 px-2 py-0.5 text-xs text-red-600"
                        >
                          -{kw}
                        </span>
                      ))}
                    </div>
                  )}

                  {/* Date */}
                  <div className="mt-2 text-xs text-muted-foreground">
                    Creada: {formatDate(config.createdAt)}
                  </div>
                </div>
                <div className="flex items-start gap-2">
                  <Button
                    variant="ghost"
                    size="icon"
                    onClick={() => navigate(`/job-offers?configurationId=${config.id}`)}
                    title="Ver ofertas"
                  >
                    <Eye className="h-4 w-4" />
                  </Button>
                  <Button
                    variant="ghost"
                    size="icon"
                    onClick={() => navigate(`/job-alerts/${config.id}/edit`)}
                    title="Editar"
                  >
                    <Pencil className="h-4 w-4" />
                  </Button>
                </div>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
