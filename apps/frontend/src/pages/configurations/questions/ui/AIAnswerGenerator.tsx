import { useState, useEffect } from "react";
import { Sparkles, Plus, Loader2, FileText, Save } from "lucide-react";
import {
  Button,
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogDescription,
  DialogFooter,
  SimpleSelect,
} from "@/shared/ui";

interface RewriteConfig {
  id: string;
  name: string;
  description?: string;
  hasPatterns: boolean;
}

interface AIAnswerGeneratorProps {
  questionText: string;
  onAnswerGenerated: (answer: string) => void;
}

export function AIAnswerGenerator({ questionText, onAnswerGenerated }: AIAnswerGeneratorProps) {
  const [configs, setConfigs] = useState<RewriteConfig[]>([]);
  const [selectedConfigId, setSelectedConfigId] = useState<string>("");
  const [loadingConfigs, setLoadingConfigs] = useState(true);
  const [generating, setGenerating] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  // Dialog for creating new config
  const [createDialogOpen, setCreateDialogOpen] = useState(false);
  const [newConfigName, setNewConfigName] = useState("");
  const [newConfigDescription, setNewConfigDescription] = useState("");
  const [creating, setCreating] = useState(false);

  // Dialog for adding patterns
  const [patternsDialogOpen, setPatternsDialogOpen] = useState(false);
  const [patternsSampleText, setPatternsSampleText] = useState("");
  const [savingPatterns, setSavingPatterns] = useState(false);

  // Language selection
  const [language, setLanguage] = useState("English");

  const languageOptions = [
    { value: "English", label: "English" },
    { value: "Spanish", label: "Español" },
    { value: "Portuguese", label: "Português" },
  ];

  const fetchConfigs = async () => {
    setLoadingConfigs(true);
    try {
      const response = await fetch("/api/rewrite-configurations");
      if (!response.ok) throw new Error("Error fetching configurations");
      const data = await response.json();
      setConfigs(data.configurations || []);
      if (data.configurations?.length > 0) {
        setSelectedConfigId(data.configurations[0].id);
      }
    } catch (err) {
      console.error(err);
    } finally {
      setLoadingConfigs(false);
    }
  };

  useEffect(() => {
    fetchConfigs();
  }, []);

  const selectedConfig = configs.find((c) => c.id === selectedConfigId);

  const handleCreateConfig = async () => {
    if (!newConfigName.trim()) return;

    setCreating(true);
    setError(null);

    try {
      const response = await fetch("/api/rewrite-configurations", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          name: newConfigName,
          description: newConfigDescription || null,
        }),
      });

      if (!response.ok) throw new Error("Error creating configuration");

      const data = await response.json();
      const newConfig = { id: data.id, name: data.name, description: data.description, hasPatterns: false };
      setConfigs((prev) => [newConfig, ...prev]);
      setSelectedConfigId(data.id);
      setCreateDialogOpen(false);
      setNewConfigName("");
      setNewConfigDescription("");

      // Automatically open patterns dialog for new config
      setPatternsDialogOpen(true);
    } catch (err) {
      setError("Error al crear la configuracion");
      console.error(err);
    } finally {
      setCreating(false);
    }
  };

  const handleSavePatterns = async () => {
    if (!selectedConfigId || !patternsSampleText.trim()) return;

    setSavingPatterns(true);
    setError(null);
    setSuccess(null);

    try {
      const response = await fetch(`/api/rewrite-configurations/${selectedConfigId}/patterns`, {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          newContent: patternsSampleText,
        }),
      });

      if (!response.ok) {
        const errorData = await response.json();
        throw new Error(errorData.message || "Error saving patterns");
      }

      // Update local state to reflect patterns were added
      setConfigs((prev) =>
        prev.map((c) =>
          c.id === selectedConfigId ? { ...c, hasPatterns: true } : c
        )
      );

      setSuccess("Patrones guardados correctamente");
      setPatternsDialogOpen(false);
      setPatternsSampleText("");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error al guardar patrones");
      console.error(err);
    } finally {
      setSavingPatterns(false);
    }
  };

  const handleGenerateAnswer = async () => {
    if (!selectedConfigId) return;

    if (!selectedConfig?.hasPatterns) {
      setPatternsDialogOpen(true);
      return;
    }

    setGenerating(true);
    setError(null);
    setSuccess(null);

    try {
      const response = await fetch("/api/rewrite-configurations/answer-question", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          configurationId: selectedConfigId,
          question: questionText,
          targetLanguage: language,
        }),
      });

      if (!response.ok) {
        const errorData = await response.json();
        throw new Error(errorData.message || "Error generating answer");
      }

      const data = await response.json();
      onAnswerGenerated(data.answer);
      setSuccess("Respuesta generada");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error al generar respuesta");
      console.error(err);
    } finally {
      setGenerating(false);
    }
  };

  if (loadingConfigs) {
    return (
      <div className="flex items-center gap-2 text-sm text-muted-foreground">
        <Loader2 className="h-4 w-4 animate-spin" />
        Cargando...
      </div>
    );
  }

  return (
    <div className="space-y-3 p-3 rounded-lg bg-muted/50 border">
      <div className="flex items-center gap-2">
        <Sparkles className="h-4 w-4 text-primary" />
        <span className="text-sm font-medium">Generar con IA</span>
      </div>

      {configs.length === 0 ? (
        <div className="text-center py-4">
          <p className="text-sm text-muted-foreground mb-3">
            No hay configuraciones de reescritura. Crea una para usar la generacion con IA.
          </p>
          <Button variant="outline" size="sm" onClick={() => setCreateDialogOpen(true)}>
            <Plus className="h-4 w-4 mr-2" />
            Crear Configuracion
          </Button>
        </div>
      ) : (
        <div className="space-y-3">
          <div className="flex gap-2">
            <div className="flex-1">
              <SimpleSelect
                options={configs.map((c) => ({
                  value: c.id,
                  label: c.name + (c.hasPatterns ? "" : " (sin patrones)"),
                }))}
                value={selectedConfigId}
                onChange={setSelectedConfigId}
                placeholder="Seleccionar configuracion..."
              />
            </div>
            <Button
              variant="outline"
              size="icon"
              onClick={() => setPatternsDialogOpen(true)}
              title="Agregar patrones"
            >
              <FileText className="h-4 w-4" />
            </Button>
            <Button
              variant="outline"
              size="icon"
              onClick={() => setCreateDialogOpen(true)}
              title="Nueva configuracion"
            >
              <Plus className="h-4 w-4" />
            </Button>
          </div>

          {/* Show warning if no patterns */}
          {selectedConfig && !selectedConfig.hasPatterns && (
            <div className="text-xs text-orange-500 bg-orange-500/10 rounded-md p-2">
              Esta configuracion no tiene patrones.
              <button
                className="underline ml-1 hover:no-underline"
                onClick={() => setPatternsDialogOpen(true)}
              >
                Agregar ahora
              </button>
            </div>
          )}

          <div className="flex gap-2">
            <div className="flex-1">
              <SimpleSelect
                options={languageOptions}
                value={language}
                onChange={setLanguage}
                placeholder="Idioma..."
              />
            </div>
            <Button
              onClick={handleGenerateAnswer}
              disabled={generating || !selectedConfigId}
            >
              {generating ? (
                <Loader2 className="h-4 w-4 animate-spin mr-2" />
              ) : (
                <Sparkles className="h-4 w-4 mr-2" />
              )}
              Generar
            </Button>
          </div>
        </div>
      )}

      {error && (
        <p className="text-sm text-destructive">{error}</p>
      )}

      {success && (
        <p className="text-sm text-green-500">{success}</p>
      )}

      {/* Create Config Dialog */}
      <Dialog open={createDialogOpen} onOpenChange={setCreateDialogOpen}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Nueva Configuracion de Reescritura</DialogTitle>
            <DialogDescription>
              Crea una configuracion para definir tu estilo de escritura.
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-4 py-4">
            <div className="space-y-2">
              <label className="text-sm font-medium">Nombre</label>
              <input
                type="text"
                value={newConfigName}
                onChange={(e) => setNewConfigName(e.target.value)}
                placeholder="Mi estilo profesional"
                className="w-full rounded-lg border border-border bg-input px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30"
              />
            </div>
            <div className="space-y-2">
              <label className="text-sm font-medium">Descripcion (opcional)</label>
              <textarea
                value={newConfigDescription}
                onChange={(e) => setNewConfigDescription(e.target.value)}
                placeholder="Para que se usara esta configuracion..."
                rows={3}
                className="w-full rounded-lg border border-border bg-input px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30 resize-none"
              />
            </div>
          </div>

          <DialogFooter>
            <Button variant="outline" onClick={() => setCreateDialogOpen(false)}>
              Cancelar
            </Button>
            <Button onClick={handleCreateConfig} disabled={creating || !newConfigName.trim()}>
              {creating ? (
                <Loader2 className="h-4 w-4 animate-spin mr-2" />
              ) : null}
              Crear
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Add Patterns Dialog */}
      <Dialog open={patternsDialogOpen} onOpenChange={setPatternsDialogOpen}>
        <DialogContent className="max-w-2xl">
          <DialogHeader>
            <DialogTitle>Agregar Patrones de Escritura</DialogTitle>
            <DialogDescription>
              Pega ejemplos de tu escritura (emails, respuestas previas, etc).
              La IA extraera tu estilo, tono y patrones para usarlos al generar respuestas.
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-4 py-4">
            <div className="space-y-2">
              <label className="text-sm font-medium">
                Texto de ejemplo
                <span className="text-muted-foreground font-normal ml-2">
                  (entre mas ejemplos, mejor)
                </span>
              </label>
              <textarea
                value={patternsSampleText}
                onChange={(e) => setPatternsSampleText(e.target.value)}
                placeholder="Pega aqui ejemplos de tu escritura...

Por ejemplo:
- Respuestas a preguntas de entrevistas
- Emails profesionales que hayas escrito
- Descripciones de tu experiencia
- Cualquier texto que represente tu estilo"
                rows={12}
                className="w-full rounded-lg border border-border bg-input px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30 resize-none font-mono"
              />
            </div>
            <p className="text-xs text-muted-foreground">
              Los patrones se acumulan: puedes agregar mas texto en cualquier momento para mejorar la configuracion.
            </p>
          </div>

          <DialogFooter>
            <Button variant="outline" onClick={() => setPatternsDialogOpen(false)}>
              Cancelar
            </Button>
            <Button
              onClick={handleSavePatterns}
              disabled={savingPatterns || !patternsSampleText.trim()}
            >
              {savingPatterns ? (
                <Loader2 className="h-4 w-4 animate-spin mr-2" />
              ) : (
                <Save className="h-4 w-4 mr-2" />
              )}
              Guardar Patrones
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
