import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowLeft, Loader2, Send, Sparkles } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, CreateLinkedInPublishConfigurationCommand, TestGeneratePreviewCommand } from "@/shared/api";

export function LinkedInPublishNewPage() {
  const navigate = useNavigate();
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [formData, setFormData] = useState({
    name: "",
    comments: "",
    instructions: "",
    publishTime: "09:00",
    isActive: true,
  });

  // Test generation state
  const [testUrl, setTestUrl] = useState("");
  const [testGenerating, setTestGenerating] = useState(false);
  const [testResult, setTestResult] = useState<string | null>(null);
  const [testError, setTestError] = useState<string | null>(null);

  const handleChange = (
    e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>
  ) => {
    const { name, value, type } = e.target;
    setFormData((prev) => ({
      ...prev,
      [name]:
        type === "checkbox"
          ? (e.target as HTMLInputElement).checked
          : value,
    }));
  };

  const handleTestGenerate = async () => {
    if (!testUrl.trim()) {
      setTestError("Ingresa una URL para probar");
      return;
    }
    if (!formData.instructions.trim()) {
      setTestError("Ingresa las instrucciones primero");
      return;
    }

    setTestGenerating(true);
    setTestResult(null);
    setTestError(null);

    try {
      const command = new TestGeneratePreviewCommand({
        url: testUrl.trim(),
        instructions: formData.instructions.trim(),
      });
      const response = await apiClient.testGeneratePreview(command);
      setTestResult(response.generatedContent || "");
    } catch (err) {
      setTestError("Error al generar el contenido de prueba");
      console.error(err);
    } finally {
      setTestGenerating(false);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setLoading(true);

    try {
      const command = new CreateLinkedInPublishConfigurationCommand({
        name: formData.name,
        comments: formData.comments || undefined,
        instructions: formData.instructions,
        publishTime: formData.publishTime,
        isActive: formData.isActive,
      });
      const response = await apiClient.createLinkedInPublishConfiguration(command);
      navigate(`/linkedin-publish/${response.id}`);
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
        <Button variant="ghost" size="icon" onClick={() => navigate("/linkedin-publish")}>
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-blue-500/20">
            <Send className="h-5 w-5 text-blue-500" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Nueva Configuración</h1>
            <p className="text-sm text-muted-foreground">
              Configura una nueva publicación programada
            </p>
          </div>
        </div>
      </div>

      {error && (
        <div className="rounded-xl border border-destructive bg-destructive/10 p-4">
          <p className="text-destructive">{error}</p>
        </div>
      )}

      <form onSubmit={handleSubmit} className="rounded-xl border bg-card p-6">
        <div className="grid gap-6">
          <div className="space-y-2">
            <label htmlFor="name" className="text-sm font-medium">
              Nombre *
            </label>
            <input
              id="name"
              name="name"
              type="text"
              required
              value={formData.name}
              onChange={handleChange}
              className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
              placeholder="Ej: Publicaciones de artículos técnicos"
            />
          </div>

          <div className="space-y-2">
            <label htmlFor="comments" className="text-sm font-medium">
              Comentarios
            </label>
            <textarea
              id="comments"
              name="comments"
              value={formData.comments}
              onChange={handleChange}
              rows={2}
              className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring resize-none"
              placeholder="Notas opcionales sobre esta configuración"
            />
          </div>

          <div className="space-y-2">
            <label htmlFor="instructions" className="text-sm font-medium">
              Instrucciones para AI *
            </label>
            <textarea
              id="instructions"
              name="instructions"
              required
              value={formData.instructions}
              onChange={handleChange}
              rows={5}
              className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring resize-none"
              placeholder="Ej: Crea una publicación profesional destacando los puntos clave del artículo. Usa un tono técnico pero accesible. Incluye una pregunta para generar interacción."
            />
            <p className="text-xs text-muted-foreground">
              Estas instrucciones se usarán para generar el contenido de cada publicación.
            </p>
          </div>

          {/* Test Generation Section */}
          <div className="rounded-lg border bg-muted/30 p-4 space-y-4">
            <div className="flex items-center gap-2">
              <Sparkles className="h-5 w-5 text-blue-500" />
              <h3 className="font-medium">Probar Generación</h3>
            </div>
            <p className="text-sm text-muted-foreground">
              Ingresa un link para ver cómo quedará la publicación con las instrucciones actuales.
            </p>
            <div className="flex gap-2">
              <input
                type="url"
                value={testUrl}
                onChange={(e) => setTestUrl(e.target.value)}
                className="flex-1 rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="https://ejemplo.com/articulo"
              />
              <Button
                type="button"
                variant="outline"
                onClick={handleTestGenerate}
                disabled={testGenerating || !formData.instructions.trim()}
              >
                {testGenerating ? (
                  <Loader2 className="h-4 w-4 animate-spin" />
                ) : (
                  "Generar"
                )}
              </Button>
            </div>
            {testError && (
              <p className="text-sm text-destructive">{testError}</p>
            )}
            {testResult && (
              <div className="rounded-lg border bg-background p-4">
                <h4 className="text-sm font-medium mb-2">Resultado:</h4>
                <p className="text-sm whitespace-pre-wrap">{testResult}</p>
              </div>
            )}
          </div>

          <div className="grid grid-cols-2 gap-4">
            <div className="space-y-2">
              <label htmlFor="publishTime" className="text-sm font-medium">
                Hora de publicación *
              </label>
              <input
                id="publishTime"
                name="publishTime"
                type="time"
                required
                value={formData.publishTime}
                onChange={handleChange}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
              />
              <p className="text-xs text-muted-foreground">
                Hora UTC a la que se publicará un link por día.
              </p>
            </div>

            <div className="space-y-2">
              <label className="text-sm font-medium">Estado</label>
              <div className="flex items-center gap-2 pt-2">
                <input
                  id="isActive"
                  name="isActive"
                  type="checkbox"
                  checked={formData.isActive}
                  onChange={handleChange}
                  className="h-4 w-4 rounded border-gray-300"
                />
                <label htmlFor="isActive" className="text-sm">
                  Configuración activa
                </label>
              </div>
              <p className="text-xs text-muted-foreground">
                Solo las configuraciones activas publican automáticamente.
              </p>
            </div>
          </div>

          <div className="flex justify-end gap-4 pt-4 border-t">
            <Button
              type="button"
              variant="outline"
              onClick={() => navigate("/linkedin-publish")}
              disabled={loading}
            >
              Cancelar
            </Button>
            <Button type="submit" disabled={loading}>
              {loading && <Loader2 className="h-4 w-4 mr-2 animate-spin" />}
              Crear Configuración
            </Button>
          </div>
        </div>
      </form>
    </div>
  );
}
