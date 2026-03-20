import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { Rss, Plus, Loader2, ChevronDown } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, ConfigurationDto, ProviderType } from "@/shared/api";
import { ConfigurationsTable } from "@/pages/configurations/ui/ConfigurationsTable";

export function FeedsPage() {
  const navigate = useNavigate();
  const [configurations, setConfigurations] = useState<ConfigurationDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [executingId, setExecutingId] = useState<string | null>(null);
  const [showNewMenu, setShowNewMenu] = useState(false);

  const handleExecute = async (id: string) => {
    setExecutingId(id);
    try {
      const response = await apiClient.executeConfiguration(id);
      if (response.success && response.processId) {
        navigate(`/processes/${response.processId}/stream-feed`);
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
        const feedConfigs = (response.configurations || []).filter(
          (config) => config.providerName === ProviderType.LinkedInFeed || config.providerName === ProviderType.TwitterFeed
        );
        setConfigurations(feedConfigs);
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
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-orange-500/20">
            <Rss className="h-5 w-5 text-orange-500" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Feeds</h1>
            <p className="text-sm text-muted-foreground">
              Gestiona tus feeds de LinkedIn y Twitter
            </p>
          </div>
        </div>
        <div className="relative">
          <Button onClick={() => setShowNewMenu(!showNewMenu)}>
            <Plus className="h-4 w-4" />
            Nuevo Feed
            <ChevronDown className="h-4 w-4 ml-1" />
          </Button>
          {showNewMenu && (
            <div className="absolute right-0 mt-2 w-48 rounded-md border bg-card shadow-lg z-10">
              <button
                className="w-full px-4 py-2 text-left hover:bg-accent rounded-t-md"
                onClick={() => {
                  navigate("/configurations/new/linkedin-feed");
                  setShowNewMenu(false);
                }}
              >
                LinkedIn Feed
              </button>
              <button
                className="w-full px-4 py-2 text-left hover:bg-accent rounded-b-md"
                onClick={() => {
                  navigate("/configurations/new/twitter-feed");
                  setShowNewMenu(false);
                }}
              >
                Twitter/X Feed
              </button>
            </div>
          )}
        </div>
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
            No hay feeds configurados todavia. Crea un nuevo feed para comenzar.
          </p>
        </div>
      )}

      {!loading && !error && configurations.length > 0 && (
        <ConfigurationsTable
          configurations={configurations}
          executingId={executingId}
          onExecute={handleExecute}
          showQuestionsColumn={false}
          showApplicationsColumn={false}
          showActionsHistoryButton={true}
        />
      )}
    </div>
  );
}
