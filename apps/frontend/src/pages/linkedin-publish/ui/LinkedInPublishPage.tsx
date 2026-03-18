import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { Send, Plus, Loader2, Clock, Link2, CheckCircle, Circle, Pencil, Trash2 } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, LinkedInPublishConfigurationListDto } from "@/shared/api";

export function LinkedInPublishPage() {
  const navigate = useNavigate();
  const [configurations, setConfigurations] = useState<LinkedInPublishConfigurationListDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [deletingId, setDeletingId] = useState<string | null>(null);

  const fetchConfigurations = async () => {
    try {
      const response = await apiClient.getAllLinkedInPublishConfigurations();
      setConfigurations(response.configurations || []);
    } catch (err) {
      setError("Error al cargar las configuraciones");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  const handleDelete = async (id: string) => {
    if (!confirm("¿Estás seguro de que quieres eliminar esta configuración?")) {
      return;
    }

    setDeletingId(id);
    try {
      await apiClient.deleteLinkedInPublishConfiguration(id);
      setConfigurations((prev) => prev.filter((c) => c.id !== id));
    } catch (err) {
      setError("Error al eliminar la configuración");
      console.error(err);
    } finally {
      setDeletingId(null);
    }
  };

  useEffect(() => {
    fetchConfigurations();
  }, []);

  const formatTime = (time: string) => {
    // time comes as "HH:mm:ss" from backend
    const parts = time.split(":");
    return `${parts[0]}:${parts[1]}`;
  };

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-blue-500/20">
            <Send className="h-5 w-5 text-blue-500" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">LinkedIn Publish</h1>
            <p className="text-sm text-muted-foreground">
              Programa publicaciones automáticas en LinkedIn
            </p>
          </div>
        </div>
        <Button onClick={() => navigate("/linkedin-publish/new")}>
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
            No hay configuraciones de publicación todavía. Crea una nueva para comenzar.
          </p>
        </div>
      )}

      {!loading && !error && configurations.length > 0 && (
        <div className="grid gap-4">
          {configurations.map((config) => (
            <div
              key={config.id}
              className="rounded-xl border bg-card p-4 hover:border-primary/50 transition-colors cursor-pointer"
              onClick={() => navigate(`/linkedin-publish/${config.id}`)}
            >
              <div className="flex items-start justify-between">
                <div className="flex-1">
                  <div className="flex items-center gap-2">
                    <h3 className="font-semibold">{config.name}</h3>
                    {config.isActive ? (
                      <span className="inline-flex items-center gap-1 rounded-full bg-green-500/20 px-2 py-0.5 text-xs text-green-600">
                        <CheckCircle className="h-3 w-3" />
                        Activo
                      </span>
                    ) : (
                      <span className="inline-flex items-center gap-1 rounded-full bg-gray-500/20 px-2 py-0.5 text-xs text-gray-600">
                        <Circle className="h-3 w-3" />
                        Inactivo
                      </span>
                    )}
                  </div>
                  {config.comments && (
                    <p className="mt-1 text-sm text-muted-foreground line-clamp-2">
                      {config.comments}
                    </p>
                  )}
                  <div className="mt-3 flex items-center gap-4 text-sm text-muted-foreground">
                    <div className="flex items-center gap-1">
                      <Clock className="h-4 w-4" />
                      <span>Publica a las {formatTime(config.publishTime || "00:00:00")}</span>
                    </div>
                    <div className="flex items-center gap-1">
                      <Link2 className="h-4 w-4" />
                      <span>
                        {config.publishedLinksCount ?? 0}/{config.totalLinksCount ?? 0} publicados
                      </span>
                    </div>
                    {(config.pendingLinksCount ?? 0) > 0 && (
                      <span className="text-orange-500">
                        {config.pendingLinksCount} pendientes
                      </span>
                    )}
                  </div>
                </div>
                <div className="flex items-center gap-2" onClick={(e) => e.stopPropagation()}>
                  <Button
                    variant="ghost"
                    size="icon"
                    onClick={() => navigate(`/linkedin-publish/${config.id}/edit`)}
                  >
                    <Pencil className="h-4 w-4" />
                  </Button>
                  <Button
                    variant="ghost"
                    size="icon"
                    disabled={deletingId === config.id}
                    onClick={() => handleDelete(config.id!)}
                  >
                    {deletingId === config.id ? (
                      <Loader2 className="h-4 w-4 animate-spin" />
                    ) : (
                      <Trash2 className="h-4 w-4 text-destructive" />
                    )}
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
