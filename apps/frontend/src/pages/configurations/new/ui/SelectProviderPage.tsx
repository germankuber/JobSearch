import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowLeft, Linkedin, Loader2 } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, ProviderDto, ProviderType } from "@/shared/api";

const PROVIDER_ICONS: Record<string, React.ReactNode> = {
  LinkedIn: <Linkedin className="h-8 w-8" />,
  RemoteYeah: <img src="/providers/remoteyeah-logo.png" alt="RemoteYeah" className="h-8 w-8" />,
};

const PROVIDER_ROUTES: Record<string, string> = {
  LinkedIn: "/configurations/new/linkedin",
  RemoteYeah: "/configurations/new/remoteyeah",
};

export function SelectProviderPage() {
  const navigate = useNavigate();
  const [providers, setProviders] = useState<ProviderDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const fetchProviders = async () => {
      try {
        const response = await apiClient.getAllProviders();
        // Filter out feed providers - they have their own section in Feeds
        const jobApplicationProviders = (response.providers || []).filter(
          (p) => p.name !== ProviderType.LinkedInFeed && p.name !== ProviderType.TwitterFeed
        );
        setProviders(jobApplicationProviders);
      } catch (err) {
        setError("Error al cargar los proveedores");
        console.error(err);
      } finally {
        setLoading(false);
      }
    };

    fetchProviders();
  }, []);

  const handleProviderSelect = (provider: ProviderDto) => {
    const route = PROVIDER_ROUTES[provider.name || ""];
    if (route) {
      navigate(route);
    }
  };

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-4">
        <Button variant="ghost" size="icon" onClick={() => navigate("/job-applications")}>
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <div>
          <h1 className="text-2xl font-bold">Seleccionar Proveedor</h1>
          <p className="text-sm text-muted-foreground">
            Elige el proveedor para tu nueva configuración
          </p>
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

      {!loading && !error && (
        <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
          {providers.map((provider) => (
            <button
              key={provider.id}
              onClick={() => handleProviderSelect(provider)}
              className="flex flex-col items-center gap-4 rounded-xl border bg-card p-6 transition-colors hover:bg-accent hover:text-accent-foreground cursor-pointer"
            >
              <div className="flex h-16 w-16 items-center justify-center rounded-full bg-primary/20 text-primary">
                {PROVIDER_ICONS[provider.name || ""] || (
                  <span className="text-2xl font-bold">
                    {provider.name?.charAt(0)}
                  </span>
                )}
              </div>
              <div className="text-center">
                <h3 className="text-lg font-semibold">{provider.name}</h3>
                {provider.description && (
                  <p className="text-sm text-muted-foreground">
                    {provider.description}
                  </p>
                )}
              </div>
            </button>
          ))}
        </div>
      )}

      {!loading && !error && providers.length === 0 && (
        <div className="rounded-xl border bg-card p-6 text-center">
          <p className="text-muted-foreground">
            No hay proveedores disponibles
          </p>
        </div>
      )}
    </div>
  );
}
