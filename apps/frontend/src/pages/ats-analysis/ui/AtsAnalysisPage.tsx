import { useState } from "react";
import {
  FileText,
  Loader2,
  Sparkles,
  AlertCircle,
  Upload,
  X,
  Link as LinkIcon,
  Type,
  FileDown,
} from "lucide-react";
import { Button } from "@/shared/ui";
import type { AnalyzeResumeAtsResponse } from "@/shared/api";
import { AtsResultView } from "./AtsResultView";

const ALLOWED_EXTENSIONS = [".pdf", ".docx"];
const MAX_FILE_SIZE_MB = 10;

type JobInputMode = "url" | "text";

function getErrorMessage(error: unknown): string {
  if (error && typeof error === "object" && "message" in error) {
    const message = (error as { message?: unknown }).message;
    if (typeof message === "string" && message.length > 0) {
      return message;
    }
  }

  return "Ocurrió un error inesperado al analizar el currículum.";
}

function isValidHttpUrl(value: string): boolean {
  try {
    const parsed = new URL(value);
    return parsed.protocol === "http:" || parsed.protocol === "https:";
  } catch {
    return false;
  }
}

export function AtsAnalysisPage() {
  const [file, setFile] = useState<File | null>(null);
  const [jobInputMode, setJobInputMode] = useState<JobInputMode>("url");
  const [jobUrl, setJobUrl] = useState("");
  const [jobDescription, setJobDescription] = useState("");
  const [company, setCompany] = useState("");
  const [loading, setLoading] = useState(false);
  const [tailoring, setTailoring] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [result, setResult] = useState<AnalyzeResumeAtsResponse | null>(null);

  const isValidFile = file !== null;
  const hasJobInput =
    jobInputMode === "url"
      ? jobUrl.trim().length > 0 && isValidHttpUrl(jobUrl.trim())
      : jobDescription.trim().length > 0;
  const canSubmit = isValidFile && hasJobInput && !loading && !tailoring;
  const canTailor = isValidFile && hasJobInput && !loading && !tailoring;

  const handleFileChange = (event: React.ChangeEvent<HTMLInputElement>) => {
    const selected = event.target.files?.[0] ?? null;
    setError(null);

    if (!selected) {
      setFile(null);
      return;
    }

    const lowerName = selected.name.toLowerCase();
    const isAllowed = ALLOWED_EXTENSIONS.some((ext) => lowerName.endsWith(ext));
    if (!isAllowed) {
      setError(`Formato no permitido. Usa: ${ALLOWED_EXTENSIONS.join(", ")}`);
      setFile(null);
      return;
    }

    if (selected.size > MAX_FILE_SIZE_MB * 1024 * 1024) {
      setError(`El archivo supera ${MAX_FILE_SIZE_MB} MB.`);
      setFile(null);
      return;
    }

    setFile(selected);
  };

  const handleClearFile = () => {
    setFile(null);
  };

  const handleTailor = async () => {
    if (!file || !hasJobInput) {
      return;
    }

    setTailoring(true);
    setError(null);

    try {
      const formData = new FormData();
      formData.append("file", file, file.name);
      if (jobInputMode === "text") {
        formData.append("jobDescription", jobDescription);
      } else {
        formData.append("jobUrl", jobUrl.trim());
      }
      if (company.trim().length > 0) {
        formData.append("company", company.trim());
      }

      const response = await fetch("/api/resume-analysis/tailor", {
        method: "POST",
        body: formData,
      });

      if (!response.ok) {
        let message = `Error ${response.status}`;
        try {
          const body = await response.json();
          if (body && typeof body.message === "string") {
            message = body.message;
          } else if (body && typeof body.detail === "string") {
            message = body.detail;
          }
        } catch {
          // ignore
        }
        throw new Error(message);
      }

      const blob = await response.blob();
      const contentDisposition = response.headers.get("Content-Disposition") ?? "";
      const filenameMatch = contentDisposition.match(/filename\*?=(?:UTF-8'')?"?([^";]+)"?/i);
      const filename = filenameMatch
        ? decodeURIComponent(filenameMatch[1])
        : `cv-tailored-${new Date().toISOString().slice(0, 10)}.docx`;

      const url = URL.createObjectURL(blob);
      const link = document.createElement("a");
      link.href = url;
      link.download = filename;
      document.body.appendChild(link);
      link.click();
      document.body.removeChild(link);
      URL.revokeObjectURL(url);
    } catch (err: unknown) {
      setError(getErrorMessage(err));
    } finally {
      setTailoring(false);
    }
  };

  const handleSubmit = async () => {
    if (!file || !hasJobInput) {
      return;
    }

    setLoading(true);
    setError(null);
    setResult(null);

    try {
      const formData = new FormData();
      formData.append("file", file, file.name);
      if (jobInputMode === "text") {
        formData.append("jobDescription", jobDescription);
      } else {
        formData.append("jobUrl", jobUrl.trim());
      }
      if (company.trim().length > 0) {
        formData.append("company", company.trim());
      }

      const response = await fetch("/api/resume-analysis/ats", {
        method: "POST",
        body: formData,
      });

      if (!response.ok) {
        let message = `Error ${response.status}`;
        try {
          const body = await response.json();
          if (body && typeof body.message === "string") {
            message = body.message;
          } else if (body && typeof body.detail === "string") {
            message = body.detail;
          }
        } catch {
          // ignore
        }
        throw new Error(message);
      }

      const data: AnalyzeResumeAtsResponse = await response.json();
      setResult(data);
    } catch (err: unknown) {
      setError(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-3">
        <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/20">
          <Sparkles className="h-5 w-5 text-primary" />
        </div>
        <div>
          <h1 className="text-2xl font-bold">Análisis ATS</h1>
          <p className="text-sm text-muted-foreground">
            Analiza tu CV contra una búsqueda y obtené el score ATS, los
            knockouts y recomendaciones accionables.
          </p>
        </div>
      </div>

      <div className="grid gap-4 lg:grid-cols-2">
        <div className="rounded-xl border bg-card p-6">
          <h2 className="text-lg font-semibold mb-4">Tu currículum</h2>
          <p className="text-xs text-muted-foreground mb-3">
            Aceptamos archivos PDF o DOCX hasta {MAX_FILE_SIZE_MB} MB.
          </p>

          {file ? (
            <div className="flex items-center justify-between rounded-lg border bg-background px-4 py-3">
              <div className="flex items-center gap-3 min-w-0">
                <FileText className="h-5 w-5 shrink-0 text-primary" />
                <div className="min-w-0">
                  <p className="truncate text-sm font-medium">{file.name}</p>
                  <p className="text-xs text-muted-foreground">
                    {(file.size / 1024).toFixed(1)} KB
                  </p>
                </div>
              </div>
              <button
                type="button"
                onClick={handleClearFile}
                className="text-muted-foreground hover:text-foreground"
                aria-label="Quitar archivo"
              >
                <X className="h-4 w-4" />
              </button>
            </div>
          ) : (
            <label
              htmlFor="resume-file"
              className="flex cursor-pointer flex-col items-center justify-center gap-2 rounded-lg border border-dashed bg-background px-4 py-8 text-center transition hover:border-primary hover:bg-primary/5"
            >
              <Upload className="h-6 w-6 text-muted-foreground" />
              <span className="text-sm font-medium">
                Subir CV (PDF o DOCX)
              </span>
              <span className="text-xs text-muted-foreground">
                Haz clic para seleccionar
              </span>
              <input
                id="resume-file"
                type="file"
                accept=".pdf,.docx"
                className="hidden"
                onChange={handleFileChange}
              />
            </label>
          )}
        </div>

        <div className="rounded-xl border bg-card p-6">
          <h2 className="text-lg font-semibold mb-4">Búsqueda</h2>

          <div className="space-y-4">
            <div className="space-y-2">
              <label htmlFor="company" className="text-sm font-medium">
                Empresa (opcional)
              </label>
              <input
                id="company"
                type="text"
                value={company}
                onChange={(e) => setCompany(e.target.value)}
                placeholder="Ej: Anthropic, Vercel, Stripe..."
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
              />
              <p className="text-xs text-muted-foreground">
                Ayuda al modelo a inferir el ATS más probable.
              </p>
            </div>

            <div className="space-y-2">
              <label className="text-sm font-medium">Fuente del puesto</label>
              <div className="inline-flex rounded-lg border bg-background p-0.5">
                <button
                  type="button"
                  onClick={() => setJobInputMode("url")}
                  className={`inline-flex items-center gap-1.5 rounded-md px-3 py-1.5 text-xs font-medium transition ${
                    jobInputMode === "url"
                      ? "bg-primary text-primary-foreground"
                      : "text-muted-foreground hover:text-foreground"
                  }`}
                >
                  <LinkIcon className="h-3.5 w-3.5" />
                  URL
                </button>
                <button
                  type="button"
                  onClick={() => setJobInputMode("text")}
                  className={`inline-flex items-center gap-1.5 rounded-md px-3 py-1.5 text-xs font-medium transition ${
                    jobInputMode === "text"
                      ? "bg-primary text-primary-foreground"
                      : "text-muted-foreground hover:text-foreground"
                  }`}
                >
                  <Type className="h-3.5 w-3.5" />
                  Texto
                </button>
              </div>
            </div>

            {jobInputMode === "url" ? (
              <div className="space-y-2">
                <label htmlFor="job-url" className="text-sm font-medium">
                  URL del puesto
                </label>
                <input
                  id="job-url"
                  type="url"
                  value={jobUrl}
                  onChange={(e) => setJobUrl(e.target.value)}
                  placeholder="https://job-boards.greenhouse.io/anthropic/jobs/..."
                  className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                />
                <p className="text-xs text-muted-foreground">
                  El backend descarga la página y extrae la descripción
                  automáticamente.
                </p>
              </div>
            ) : (
              <div className="space-y-2">
                <label
                  htmlFor="job-description"
                  className="text-sm font-medium"
                >
                  Descripción del puesto
                </label>
                <textarea
                  id="job-description"
                  value={jobDescription}
                  onChange={(e) => setJobDescription(e.target.value)}
                  placeholder="Pega aquí la descripción completa del puesto..."
                  rows={10}
                  className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring resize-y"
                />
                <p className="text-xs text-muted-foreground">
                  {jobDescription.length.toLocaleString()} caracteres
                </p>
              </div>
            )}
          </div>
        </div>
      </div>

      {error && (
        <div className="flex items-center gap-2 rounded-lg border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive">
          <AlertCircle className="h-4 w-4 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      <div className="flex justify-end gap-2">
        <Button
          variant="outline"
          onClick={handleTailor}
          disabled={!canTailor}
          title="Reescribe tu CV para alinearlo con la búsqueda y descarga un .docx"
        >
          {tailoring ? (
            <Loader2 className="h-4 w-4 animate-spin" />
          ) : (
            <FileDown className="h-4 w-4" />
          )}
          {tailoring ? "Reescribiendo..." : "Reescribir CV"}
        </Button>
        <Button onClick={handleSubmit} disabled={!canSubmit}>
          {loading ? (
            <Loader2 className="h-4 w-4 animate-spin" />
          ) : (
            <Sparkles className="h-4 w-4" />
          )}
          {loading ? "Analizando..." : "Analizar ATS"}
        </Button>
      </div>

      {result && <AtsResultView result={result} />}
    </div>
  );
}
