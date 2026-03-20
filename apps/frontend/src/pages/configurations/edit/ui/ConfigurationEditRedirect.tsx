import { useEffect, useState } from "react";
import { useParams, useNavigate } from "react-router-dom";
import { Loader2 } from "lucide-react";
import { apiClient } from "@/shared/api";

export function ConfigurationEditRedirect() {
  const { configurationId } = useParams<{ configurationId: string }>();
  const navigate = useNavigate();
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const detectProviderAndRedirect = async () => {
      if (!configurationId) {
        navigate("/configurations");
        return;
      }

      try {
        // First try LinkedIn configuration
        try {
          await apiClient.getLinkedinConfiguration(configurationId);
          navigate(`/configurations/${configurationId}/edit/linkedin`, { replace: true });
          return;
        } catch {
          // Not a LinkedIn configuration, try LinkedIn Feed
        }

        // Try LinkedIn Feed configuration
        try {
          await apiClient.getLinkedInFeedConfiguration(configurationId);
          navigate(`/configurations/${configurationId}/edit/linkedin-feed`, { replace: true });
          return;
        } catch {
          // Not a LinkedIn Feed configuration either
        }

        // Try RemoteYeah configuration
        try {
          await apiClient.getRemoteYeahConfiguration(configurationId);
          navigate(`/configurations/${configurationId}/edit/remoteyeah`, { replace: true });
          return;
        } catch {
          // Not a RemoteYeah configuration either
        }

        // Try Twitter Feed configuration
        try {
          await apiClient.getTwitterFeedConfiguration(configurationId);
          navigate(`/configurations/${configurationId}/edit/twitter-feed`, { replace: true });
          return;
        } catch {
          // Not a Twitter Feed configuration either
        }

        setError("Tipo de configuracion no soportado");
      } catch (err) {
        setError("Error al cargar la configuracion");
        console.error(err);
      }
    };

    detectProviderAndRedirect();
  }, [configurationId, navigate]);

  if (error) {
    return (
      <div className="flex flex-col items-center justify-center py-12 gap-4">
        <p className="text-destructive">{error}</p>
        <button
          onClick={() => navigate("/configurations")}
          className="text-sm text-primary hover:underline"
        >
          Volver a configuraciones
        </button>
      </div>
    );
  }

  return (
    <div className="flex items-center justify-center py-12">
      <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
    </div>
  );
}
