import { useState, useEffect } from "react";
import { Sparkles, Plus, Loader2 } from "lucide-react";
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

  // Dialog for creating new config
  const [createDialogOpen, setCreateDialogOpen] = useState(false);
  const [newConfigName, setNewConfigName] = useState("");
  const [newConfigDescription, setNewConfigDescription] = useState("");
  const [creating, setCreating] = useState(false);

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
      setConfigs((prev) => [
        { id: data.id, name: data.name, description: data.description, hasPatterns: false },
        ...prev,
      ]);
      setSelectedConfigId(data.id);
      setCreateDialogOpen(false);
      setNewConfigName("");
      setNewConfigDescription("");
    } catch (err) {
      setError("Error al crear la configuracion");
      console.error(err);
    } finally {
      setCreating(false);
    }
  };

  const handleGenerateAnswer = async () => {
    if (!selectedConfigId) return;

    const selectedConfig = configs.find((c) => c.id === selectedConfigId);
    if (!selectedConfig?.hasPatterns) {
      setError("La configuracion seleccionada no tiene patrones. Agrega patrones primero.");
      return;
    }

    setGenerating(true);
    setError(null);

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
            <Button variant="outline" size="icon" onClick={() => setCreateDialogOpen(true)}>
              <Plus className="h-4 w-4" />
            </Button>
          </div>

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
    </div>
  );
}
