import { useState, useEffect } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { ArrowLeft, Loader2 } from "lucide-react";
import { Button, Slider } from "@/shared/ui";
import { apiClient, UpdateRemoteYeahConfigurationCommand } from "@/shared/api";

export function RemoteYeahEditPage() {
  const navigate = useNavigate();
  const { configurationId } = useParams<{ configurationId: string }>();
  const [loading, setLoading] = useState(false);
  const [loadingData, setLoadingData] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [formData, setFormData] = useState({
    name: "",
    description: "",
    searchParams: "",
    maxNeedsAnswersBeforeStop: 2,
  });

  useEffect(() => {
    const loadConfiguration = async () => {
      if (!configurationId) return;

      try {
        const response = await apiClient.getRemoteYeahConfiguration(configurationId);
        setFormData({
          name: response.name ?? "",
          description: response.description ?? "",
          searchParams: response.searchParams ?? "",
          maxNeedsAnswersBeforeStop: response.maxNeedsAnswersBeforeStop ?? 2,
        });
      } catch (err) {
        setError("Error al cargar la configuracion");
        console.error(err);
      } finally {
        setLoadingData(false);
      }
    };

    loadConfiguration();
  }, [configurationId]);

  const handleChange = (
    e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>
  ) => {
    const { name, value, type } = e.target;
    setFormData((prev) => ({
      ...prev,
      [name]:
        type === "number" || type === "range"
          ? parseInt(value, 10) || 0
          : value,
    }));
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!configurationId) return;

    setLoading(true);
    setError(null);

    try {
      const command = new UpdateRemoteYeahConfigurationCommand({
        id: configurationId,
        name: formData.name,
        description: formData.description || undefined,
        searchParams: formData.searchParams,
        maxNeedsAnswersBeforeStop: formData.maxNeedsAnswersBeforeStop,
      });

      await apiClient.updateRemoteYeahConfiguration(configurationId, command);
      navigate("/configurations");
    } catch (err) {
      setError("Error al actualizar la configuracion");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  if (loadingData) {
    return (
      <div className="flex items-center justify-center py-12">
        <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-4">
        <Button
          variant="ghost"
          size="icon"
          onClick={() => navigate("/configurations")}
        >
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/20">
            <img src="/providers/remoteyeah-logo.png" alt="RemoteYeah" className="h-6 w-6" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Editar Configuracion de RemoteYeah</h1>
            <p className="text-sm text-muted-foreground">
              Modifica los parametros de busqueda de empleos remotos en RemoteYeah
            </p>
          </div>
        </div>
      </div>

      {error && (
        <div className="rounded-xl border border-destructive bg-destructive/10 p-4">
          <p className="text-destructive">{error}</p>
        </div>
      )}

      <form onSubmit={handleSubmit} className="space-y-6">
        <div className="rounded-xl border bg-card p-6">
          <h2 className="mb-4 text-lg font-semibold">Informacion General</h2>
          <div className="grid gap-4 md:grid-cols-2">
            <div className="space-y-2">
              <label htmlFor="name" className="text-sm font-medium">
                Nombre de la Configuracion *
              </label>
              <input
                id="name"
                name="name"
                type="text"
                required
                value={formData.name}
                onChange={handleChange}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="Ej: Busqueda Remote Frontend"
              />
            </div>
            <div className="space-y-2">
              <label htmlFor="description" className="text-sm font-medium">
                Descripcion
              </label>
              <input
                id="description"
                name="description"
                type="text"
                value={formData.description}
                onChange={handleChange}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="Descripcion opcional"
              />
            </div>
          </div>
        </div>

        <div className="rounded-xl border bg-card p-6">
          <h2 className="mb-4 text-lg font-semibold">Parametros de Busqueda</h2>
          <div className="space-y-4">
            <div className="space-y-2">
              <label htmlFor="searchParams" className="text-sm font-medium">
                Parametros de Busqueda *
              </label>
              <input
                id="searchParams"
                name="searchParams"
                type="text"
                required
                value={formData.searchParams}
                onChange={handleChange}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="Ej: react-developer-remote"
              />
              <p className="text-xs text-muted-foreground">
                Este valor se agregara a la URL: https://remoteyeah.com/<strong>{formData.searchParams || "tu-busqueda"}</strong>
              </p>
            </div>
          </div>
        </div>

        <div className="rounded-xl border bg-card p-6">
          <h2 className="mb-4 text-lg font-semibold">Configuracion Avanzada</h2>
          <div className="grid gap-4 md:grid-cols-2">
            <div className="space-y-2">
              <Slider
                value={formData.maxNeedsAnswersBeforeStop}
                onChange={(value) => setFormData((prev) => ({ ...prev, maxNeedsAnswersBeforeStop: value }))}
                min={1}
                max={20}
                label="Maximo de preguntas sin respuesta"
              />
              <p className="text-xs text-muted-foreground">
                El proceso se detendra cuando encuentre este numero de trabajos que requieren respuestas manuales.
              </p>
            </div>
          </div>
        </div>

        <div className="flex justify-end gap-3">
          <Button
            type="button"
            variant="outline"
            onClick={() => navigate("/configurations")}
          >
            Cancelar
          </Button>
          <Button type="submit" disabled={loading}>
            {loading && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
            Guardar Cambios
          </Button>
        </div>
      </form>
    </div>
  );
}
