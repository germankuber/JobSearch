import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowLeft, Loader2, Linkedin } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, CreateLinkedinConfigurationCommand } from "@/shared/api";

export function LinkedinConfigPage() {
  const navigate = useNavigate();
  const [loading, setLoading] = useState(false);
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
    setLoading(true);
    setError(null);

    try {
      const command = new CreateLinkedinConfigurationCommand({
        name: formData.name,
        description: formData.description || undefined,
        title: formData.title,
        skill: formData.skill || undefined,
        company: formData.company || undefined,
        city: formData.city || undefined,
        country: formData.country || undefined,
        easyApply: formData.easyApply,
        maxNeedsAnswersBeforeStop: formData.maxNeedsAnswersBeforeStop,
      });

      await apiClient.createLinkedinConfiguration(command);
      navigate("/configurations");
    } catch (err) {
      setError("Error al crear la configuración");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-4">
        <Button
          variant="ghost"
          size="icon"
          onClick={() => navigate("/configurations/new")}
        >
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/20">
            <Linkedin className="h-5 w-5 text-primary" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Nueva Configuración de LinkedIn</h1>
            <p className="text-sm text-muted-foreground">
              Configura los parámetros de búsqueda de empleos en LinkedIn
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
          <h2 className="mb-4 text-lg font-semibold">Información General</h2>
          <div className="grid gap-4 md:grid-cols-2">
            <div className="space-y-2">
              <label htmlFor="name" className="text-sm font-medium">
                Nombre de la Configuración *
              </label>
              <input
                id="name"
                name="name"
                type="text"
                required
                value={formData.name}
                onChange={handleChange}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="Ej: Búsqueda Frontend Senior"
              />
            </div>
            <div className="space-y-2">
              <label htmlFor="description" className="text-sm font-medium">
                Descripción
              </label>
              <input
                id="description"
                name="description"
                type="text"
                value={formData.description}
                onChange={handleChange}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="Descripción opcional"
              />
            </div>
          </div>
        </div>

        <div className="rounded-xl border bg-card p-6">
          <h2 className="mb-4 text-lg font-semibold">Criterios de Búsqueda</h2>
          <div className="grid gap-4 md:grid-cols-2">
            <div className="space-y-2">
              <label htmlFor="title" className="text-sm font-medium">
                Título del Puesto *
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
                País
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
            <div className="flex items-center gap-3 pt-6">
              <input
                id="easyApply"
                name="easyApply"
                type="checkbox"
                checked={formData.easyApply}
                onChange={handleChange}
                className="h-4 w-4 rounded border bg-background"
              />
              <label htmlFor="easyApply" className="text-sm font-medium">
                Solo Easy Apply
              </label>
            </div>
          </div>
        </div>

        <div className="rounded-xl border bg-card p-6">
          <h2 className="mb-4 text-lg font-semibold">Configuración Avanzada</h2>
          <div className="grid gap-4 md:grid-cols-2">
            <div className="space-y-2">
              <label htmlFor="maxNeedsAnswersBeforeStop" className="text-sm font-medium">
                Maximo de preguntas sin respuesta antes de parar: {formData.maxNeedsAnswersBeforeStop}
              </label>
              <input
                id="maxNeedsAnswersBeforeStop"
                name="maxNeedsAnswersBeforeStop"
                type="range"
                min="1"
                max="20"
                value={formData.maxNeedsAnswersBeforeStop}
                onChange={handleChange}
                className="w-full"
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
            Crear Configuración
          </Button>
        </div>
      </form>
    </div>
  );
}
