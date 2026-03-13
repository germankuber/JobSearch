import { useState, useEffect } from "react";
import { Settings, Save, Loader2, CheckCircle, AlertCircle, Eye, EyeOff } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, CreateGlobalConfigurationCommand, UpdateGlobalConfigurationCommand } from "@/shared/api";

export function SettingsPage() {
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [exists, setExists] = useState(false);
  const [showApiKey, setShowApiKey] = useState(false);

  const [openAiApiKey, setOpenAiApiKey] = useState("");

  useEffect(() => {
    loadSettings();
  }, []);

  const loadSettings = async () => {
    setLoading(true);
    setError(null);

    try {
      const response = await apiClient.getGlobalConfiguration();
      setOpenAiApiKey(response.openAiApiKey || "");
      setExists(true);
    } catch (err: unknown) {
      if (err && typeof err === "object" && "status" in err && err.status === 404) {
        setExists(false);
      } else {
        setError("Error al cargar la configuración");
        console.error(err);
      }
    } finally {
      setLoading(false);
    }
  };

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    setSuccess(null);

    try {
      if (exists) {
        const command = new UpdateGlobalConfigurationCommand({
          openAiApiKey: openAiApiKey || undefined,
        });
        await apiClient.updateGlobalConfiguration(command);
      } else {
        const command = new CreateGlobalConfigurationCommand({
          openAiApiKey: openAiApiKey || undefined,
        });
        await apiClient.createGlobalConfiguration(command);
        setExists(true);
      }
      setSuccess("Configuración guardada correctamente");
    } catch (err) {
      setError("Error al guardar la configuración");
      console.error(err);
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center h-64">
        <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-3">
        <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/20">
          <Settings className="h-5 w-5 text-primary" />
        </div>
        <div>
          <h1 className="text-2xl font-bold">Settings</h1>
          <p className="text-sm text-muted-foreground">
            Configuración global de la aplicación
          </p>
        </div>
      </div>

      <div className="rounded-xl border bg-card p-6">
        <h2 className="text-lg font-semibold mb-4">API Keys</h2>

        <div className="space-y-4">
          <div className="space-y-2">
            <label htmlFor="openai-api-key" className="text-sm font-medium">
              OpenAI API Key
            </label>
            <div className="flex gap-2">
              <div className="relative flex-1">
                <input
                  id="openai-api-key"
                  type={showApiKey ? "text" : "password"}
                  value={openAiApiKey}
                  onChange={(e: React.ChangeEvent<HTMLInputElement>) => setOpenAiApiKey(e.target.value)}
                  placeholder="sk-..."
                  className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring pr-10"
                />
                <button
                  type="button"
                  onClick={() => setShowApiKey(!showApiKey)}
                  className="absolute right-3 top-1/2 -translate-y-1/2 text-muted-foreground hover:text-foreground"
                >
                  {showApiKey ? (
                    <EyeOff className="h-4 w-4" />
                  ) : (
                    <Eye className="h-4 w-4" />
                  )}
                </button>
              </div>
            </div>
            <p className="text-xs text-muted-foreground">
              Tu API key de OpenAI para funcionalidades de IA
            </p>
          </div>
        </div>

        {error && (
          <div className="mt-4 text-sm text-destructive flex items-center gap-2">
            <AlertCircle className="h-4 w-4" />
            {error}
          </div>
        )}

        {success && (
          <div className="mt-4 text-sm text-green-500 flex items-center gap-2">
            <CheckCircle className="h-4 w-4" />
            {success}
          </div>
        )}

        <div className="mt-6">
          <Button onClick={handleSave} disabled={saving}>
            {saving ? (
              <Loader2 className="h-4 w-4 animate-spin" />
            ) : (
              <Save className="h-4 w-4" />
            )}
            Guardar
          </Button>
        </div>
      </div>
    </div>
  );
}
