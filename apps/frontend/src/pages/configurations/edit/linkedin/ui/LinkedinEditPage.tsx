import { useState, useEffect } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { ArrowLeft, Loader2, Linkedin } from "lucide-react";
import { Button, Switch, Slider } from "@/shared/ui";
import { apiClient, UpdateLinkedinConfigurationCommand, SearchFilterDto } from "@/shared/api";
import { SearchFilterForm, SearchFilterData } from "@/shared/components";

const defaultSearchFilter: SearchFilterData = {
  includeKeywords: [],
  excludeKeywords: [],
  aiFilteringEnabled: false,
  aiFilteringInstructions: "",
  aiFilteringThreshold: 70,
};

export function LinkedinEditPage() {
  const navigate = useNavigate();
  const { configurationId } = useParams<{ configurationId: string }>();
  const [loading, setLoading] = useState(false);
  const [loadingData, setLoadingData] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [formData, setFormData] = useState({
    name: "",
    description: "",
    title: "",
    skill: "",
    company: "",
    city: "",
    country: "",
    easyApply: true,
    maxNeedsAnswersBeforeStop: 2,
  });

  const [searchFilter, setSearchFilter] = useState<SearchFilterData>(defaultSearchFilter);

  useEffect(() => {
    const loadConfiguration = async () => {
      if (!configurationId) return;

      try {
        const response = await apiClient.getLinkedinConfiguration(configurationId);
        setFormData({
          name: response.name ?? "",
          description: response.description ?? "",
          title: response.title ?? "",
          skill: response.skill ?? "",
          company: response.company ?? "",
          city: response.city ?? "",
          country: response.country ?? "",
          easyApply: response.easyApply ?? true,
          maxNeedsAnswersBeforeStop: response.maxNeedsAnswersBeforeStop ?? 2,
        });

        if (response.searchFilter) {
          setSearchFilter({
            includeKeywords: response.searchFilter.includeKeywords ?? [],
            excludeKeywords: response.searchFilter.excludeKeywords ?? [],
            aiFilteringEnabled: response.searchFilter.aiFilteringEnabled ?? false,
            aiFilteringInstructions: response.searchFilter.aiFilteringInstructions ?? "",
            aiFilteringThreshold: response.searchFilter.aiFilteringThreshold ?? 70,
          });
        }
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
        type === "checkbox"
          ? (e.target as HTMLInputElement).checked
          : type === "number" || type === "range"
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
      // Only include SearchFilter if it has any filtering configured
      const hasSearchFilter =
        searchFilter.includeKeywords.length > 0 ||
        searchFilter.excludeKeywords.length > 0 ||
        searchFilter.aiFilteringEnabled;

      const searchFilterDto = hasSearchFilter
        ? new SearchFilterDto({
            includeKeywords: searchFilter.includeKeywords,
            excludeKeywords: searchFilter.excludeKeywords,
            aiFilteringEnabled: searchFilter.aiFilteringEnabled,
            aiFilteringInstructions: searchFilter.aiFilteringInstructions || undefined,
            aiFilteringThreshold: searchFilter.aiFilteringThreshold,
          })
        : undefined;

      const command = new UpdateLinkedinConfigurationCommand({
        id: configurationId,
        name: formData.name,
        description: formData.description || undefined,
        title: formData.title,
        skill: formData.skill || undefined,
        company: formData.company || undefined,
        city: formData.city || undefined,
        country: formData.country || undefined,
        easyApply: formData.easyApply,
        maxNeedsAnswersBeforeStop: formData.maxNeedsAnswersBeforeStop,
        searchFilter: searchFilterDto,
      });

      await apiClient.updateLinkedinConfiguration(configurationId, command);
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
            <Linkedin className="h-5 w-5 text-primary" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Editar Configuracion de LinkedIn</h1>
            <p className="text-sm text-muted-foreground">
              Modifica los parametros de busqueda de empleos en LinkedIn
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
                placeholder="Ej: Busqueda Frontend Senior"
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
          <h2 className="mb-4 text-lg font-semibold">Criterios de Busqueda</h2>
          <div className="grid gap-4 md:grid-cols-2">
            <div className="space-y-2">
              <label htmlFor="title" className="text-sm font-medium">
                Titulo del Puesto *
              </label>
              <input
                id="title"
                name="title"
                type="text"
                required
                value={formData.title}
                onChange={handleChange}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="Ej: Frontend Developer"
              />
            </div>
            <div className="space-y-2">
              <label htmlFor="skill" className="text-sm font-medium">
                Habilidad
              </label>
              <input
                id="skill"
                name="skill"
                type="text"
                value={formData.skill}
                onChange={handleChange}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="Ej: React, TypeScript"
              />
            </div>
            <div className="space-y-2">
              <label htmlFor="company" className="text-sm font-medium">
                Empresa
              </label>
              <input
                id="company"
                name="company"
                type="text"
                value={formData.company}
                onChange={handleChange}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="Ej: Google, Microsoft"
              />
            </div>
            <div className="space-y-2">
              <label htmlFor="city" className="text-sm font-medium">
                Ciudad
              </label>
              <input
                id="city"
                name="city"
                type="text"
                value={formData.city}
                onChange={handleChange}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="Ej: Buenos Aires"
              />
            </div>
            <div className="space-y-2">
              <label htmlFor="country" className="text-sm font-medium">
                Pais
              </label>
              <input
                id="country"
                name="country"
                type="text"
                value={formData.country}
                onChange={handleChange}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="Ej: Argentina"
              />
            </div>
            <div className="pt-6">
              <Switch
                checked={formData.easyApply}
                onChange={(checked) => setFormData((prev) => ({ ...prev, easyApply: checked }))}
                label="Solo Easy Apply"
                description="Filtrar solo trabajos con aplicacion rapida"
              />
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

        {/* Search Filters */}
        <div>
          <h2 className="mb-4 text-lg font-semibold">Filtros de Busqueda</h2>
          <SearchFilterForm value={searchFilter} onChange={setSearchFilter} />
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
