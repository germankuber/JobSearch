import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { Briefcase, Plus, Loader2 } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, ConfigurationDto, ProviderType } from "@/shared/api";
import { ConfigurationsTable } from "@/pages/configurations/ui/ConfigurationsTable";

export function JobApplicationsPage() {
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
        navigate(`/processes/${response.processId}/stream`);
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
        const jobApplicationConfigs = (response.configurations || []).filter(
          (config) =>
            config.providerName === ProviderType.LinkedIn ||
            config.providerName === ProviderType.RemoteYeah
        );
        setConfigurations(jobApplicationConfigs);
      } catch (err) {
        setError("Error al cargar las configuraciones");
        console.error(err);
      } finally {
        setLoading(false);
      }
    };

    fetchConfigurations();
  }, []);

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/20">
            <Briefcase className="h-5 w-5 text-primary" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Aplicaciones</h1>
            <p className="text-sm text-muted-foreground">
              Gestiona tus configuraciones de aplicacion de empleo
            </p>
          </div>
        </div>
        <Button onClick={() => navigate("/configurations/new")}>
          <Plus className="h-4 w-4" />
          Nueva Configuracion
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
            No hay configuraciones de aplicacion todavia. Crea una nueva
            configuracion para comenzar.
          </p>
        </div>
      )}

      {!loading && !error && configurations.length > 0 && (
        <ConfigurationsTable
          configurations={configurations}
          executingId={executingId}
          onExecute={handleExecute}
          showQuestionsColumn={true}
          showApplicationsColumn={true}
        />
      )}
    </div>
  );
}
