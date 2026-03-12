import { useState, useRef } from "react";
import { Home, Upload, FileText, Trash2, Loader2, CheckCircle, AlertCircle } from "lucide-react";
import { Button } from "@/shared/ui";
import { useResume } from "@/shared/contexts";
import { apiClient, FileParameter } from "@/shared/api";

export function DashboardPage() {
  const { hasResume, isLoading, refetch } = useResume();
  const [uploading, setUploading] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const fileInputRef = useRef<HTMLInputElement>(null);

  const handleFileSelect = async (event: React.ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    if (!file) return;

    setUploading(true);
    setError(null);
    setSuccess(null);

    try {
      const fileParam: FileParameter = {
        data: file,
        fileName: file.name,
      };

      await apiClient.uploadResume(fileParam);
      setSuccess("CV subido correctamente");
      await refetch();
    } catch (err) {
      setError("Error al subir el CV");
      console.error(err);
    } finally {
      setUploading(false);
      if (fileInputRef.current) {
        fileInputRef.current.value = "";
      }
    }
  };

  const handleDelete = async () => {
    setDeleting(true);
    setError(null);
    setSuccess(null);

    try {
      await apiClient.deleteResume();
      setSuccess("CV eliminado correctamente");
      await refetch();
    } catch (err) {
      setError("Error al eliminar el CV");
      console.error(err);
    } finally {
      setDeleting(false);
    }
  };

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-3">
        <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/20">
          <Home className="h-5 w-5 text-primary" />
        </div>
        <div>
          <h1 className="text-2xl font-bold">Dashboard</h1>
          <p className="text-sm text-muted-foreground">
            Bienvenido a JobSearch
          </p>
        </div>
      </div>

      {/* Resume Upload Section */}
      <div className={`rounded-xl border p-6 ${hasResume ? "bg-green-500/5 border-green-500/20" : "bg-orange-500/5 border-orange-500/20"}`}>
        <div className="flex items-start gap-4">
          <div className={`flex h-12 w-12 shrink-0 items-center justify-center rounded-lg ${hasResume ? "bg-green-500/20" : "bg-orange-500/20"}`}>
            {isLoading ? (
              <Loader2 className="h-6 w-6 animate-spin text-muted-foreground" />
            ) : hasResume ? (
              <CheckCircle className="h-6 w-6 text-green-500" />
            ) : (
              <AlertCircle className="h-6 w-6 text-orange-500" />
            )}
          </div>
          <div className="flex-1">
            <h3 className="font-semibold text-lg">
              {hasResume ? "CV Subido" : "Sube tu CV"}
            </h3>
            <p className="text-sm text-muted-foreground mt-1">
              {hasResume
                ? "Tu CV está listo para ser usado en las aplicaciones automáticas."
                : "Para comenzar a usar JobSearch, primero debes subir tu CV. Este será utilizado para rellenar automáticamente los formularios de aplicación."}
            </p>

            {error && (
              <div className="mt-3 text-sm text-destructive flex items-center gap-2">
                <AlertCircle className="h-4 w-4" />
                {error}
              </div>
            )}

            {success && (
              <div className="mt-3 text-sm text-green-500 flex items-center gap-2">
                <CheckCircle className="h-4 w-4" />
                {success}
              </div>
            )}

            <div className="mt-4 flex gap-3">
              <input
                type="file"
                ref={fileInputRef}
                onChange={handleFileSelect}
                accept=".pdf,.doc,.docx,.odt,.rtf"
                className="hidden"
              />

              <Button
                onClick={() => fileInputRef.current?.click()}
                disabled={uploading || deleting}
                variant={hasResume ? "outline" : "default"}
              >
                {uploading ? (
                  <Loader2 className="h-4 w-4 animate-spin" />
                ) : hasResume ? (
                  <FileText className="h-4 w-4" />
                ) : (
                  <Upload className="h-4 w-4" />
                )}
                {hasResume ? "Reemplazar CV" : "Subir CV"}
              </Button>

              {hasResume && (
                <Button
                  variant="destructive"
                  onClick={handleDelete}
                  disabled={uploading || deleting}
                >
                  {deleting ? (
                    <Loader2 className="h-4 w-4 animate-spin" />
                  ) : (
                    <Trash2 className="h-4 w-4" />
                  )}
                  Eliminar CV
                </Button>
              )}
            </div>

            <p className="text-xs text-muted-foreground mt-3">
              Formatos aceptados: PDF, DOC, DOCX, ODT, RTF
            </p>
          </div>
        </div>
      </div>

      <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
        <div className="rounded-xl border bg-card p-6">
          <h3 className="font-semibold">Providers</h3>
          <p className="text-sm text-muted-foreground">
            Gestiona tus providers de búsqueda
          </p>
        </div>
        <div className="rounded-xl border bg-card p-6">
          <h3 className="font-semibold">Configuraciones</h3>
          <p className="text-sm text-muted-foreground">
            Configura tus búsquedas de LinkedIn
          </p>
        </div>
        <div className="rounded-xl border bg-card p-6">
          <h3 className="font-semibold">Búsquedas</h3>
          <p className="text-sm text-muted-foreground">
            Historial de búsquedas realizadas
          </p>
        </div>
      </div>
    </div>
  );
}
