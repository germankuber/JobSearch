import { useState } from "react";
import {
  ExternalLink,
  Loader2,
  Briefcase,
  CheckCircle,
  XCircle,
  AlertTriangle,
  Ban,
  XOctagon,
  FileText,
  ChevronDown,
  ChevronUp,
  HelpCircle,
  Calendar,
  Building2,
  Link2,
} from "lucide-react";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  Button,
} from "@/shared/ui";
import { AppliedJobStatus, FormQuestionStatus } from "@/shared/api";

interface AppliedJobInfo {
  id: string;
  jobTitle?: string;
  company?: string;
  status?: AppliedJobStatus;
}

interface AppliedJobQuestionDto {
  id: string;
  questionText: string;
  answer?: string;
  status: FormQuestionStatus;
}

interface AppliedJobDetail {
  id: string;
  url: string;
  jobTitle?: string;
  company?: string;
  status: AppliedJobStatus;
  error?: string;
  jobDescription?: string;
  appliedAt: string;
  processId: string;
  configurationId: string;
  configurationName: string;
  questions: AppliedJobQuestionDto[];
}

interface AppliedJobsPopupProps {
  appliedJobs: AppliedJobInfo[];
  maxVisible?: number;
  label?: string;
}

export function AppliedJobsPopup({
  appliedJobs,
  maxVisible = 3,
  label = "Relacionada con:",
}: AppliedJobsPopupProps) {
  const [selectedJobId, setSelectedJobId] = useState<string | null>(null);
  const [jobDetail, setJobDetail] = useState<AppliedJobDetail | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [showDescription, setShowDescription] = useState(false);

  const fetchJobDetail = async (jobId: string) => {
    setLoading(true);
    setError(null);
    setJobDetail(null);
    setShowDescription(false);

    try {
      const response = await fetch(`/api/applied-jobs/${jobId}`);
      if (!response.ok) {
        throw new Error("Error al cargar el detalle");
      }
      const data = await response.json();
      setJobDetail(data);
    } catch (err) {
      setError("Error al cargar el detalle de la aplicacion");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  const handleJobClick = (jobId: string) => {
    setSelectedJobId(jobId);
    fetchJobDetail(jobId);
  };

  const handleClose = () => {
    setSelectedJobId(null);
    setJobDetail(null);
    setError(null);
  };

  const formatDate = (dateString: string | undefined) => {
    if (!dateString) return "-";
    const date = new Date(dateString);
    return new Intl.DateTimeFormat("es-AR", {
      dateStyle: "medium",
      timeStyle: "short",
    }).format(date);
  };

  const getStatusBadge = (status: AppliedJobStatus | undefined) => {
    switch (status) {
      case AppliedJobStatus.Applied:
        return (
          <span className="inline-flex items-center gap-1.5 rounded-full bg-green-500/20 px-3 py-1.5 text-sm font-medium text-green-400 border border-green-500/30">
            <CheckCircle className="h-4 w-4" />
            Aplicado
          </span>
        );
      case AppliedJobStatus.NeedsAnswers:
        return (
          <span className="inline-flex items-center gap-1.5 rounded-full bg-orange-500/20 px-3 py-1.5 text-sm font-medium text-orange-400 border border-orange-500/30">
            <AlertTriangle className="h-4 w-4" />
            Necesita Respuestas
          </span>
        );
      case AppliedJobStatus.AlreadyApplied:
        return (
          <span className="inline-flex items-center gap-1.5 rounded-full bg-blue-500/20 px-3 py-1.5 text-sm font-medium text-blue-400 border border-blue-500/30">
            <CheckCircle className="h-4 w-4" />
            Ya Aplicado
          </span>
        );
      case AppliedJobStatus.Error:
        return (
          <span className="inline-flex items-center gap-1.5 rounded-full bg-red-500/20 px-3 py-1.5 text-sm font-medium text-red-400 border border-red-500/30">
            <XCircle className="h-4 w-4" />
            Error
          </span>
        );
      case AppliedJobStatus.NotSupported:
        return (
          <span className="inline-flex items-center gap-1.5 rounded-full bg-purple-500/20 px-3 py-1.5 text-sm font-medium text-purple-400 border border-purple-500/30">
            <Ban className="h-4 w-4" />
            No Soportado
          </span>
        );
      default:
        if ((status as unknown as number) === 5) {
          return (
            <span className="inline-flex items-center gap-1.5 rounded-full bg-gray-500/20 px-3 py-1.5 text-sm font-medium text-gray-400 border border-gray-500/30">
              <XOctagon className="h-4 w-4" />
              Cancelado
            </span>
          );
        }
        return null;
    }
  };

  const getQuestionStatusBadge = (status: FormQuestionStatus | undefined) => {
    switch (status) {
      case FormQuestionStatus.Answered:
        return (
          <span className="inline-flex items-center rounded-full bg-green-500/20 px-2.5 py-1 text-xs font-medium text-green-400 border border-green-500/30">
            Respondida
          </span>
        );
      case FormQuestionStatus.Pending:
        return (
          <span className="inline-flex items-center rounded-full bg-orange-500/20 px-2.5 py-1 text-xs font-medium text-orange-400 border border-orange-500/30">
            Pendiente
          </span>
        );
      case FormQuestionStatus.Skipped:
        return (
          <span className="inline-flex items-center rounded-full bg-yellow-500/20 px-2.5 py-1 text-xs font-medium text-yellow-400 border border-yellow-500/30">
            Omitida
          </span>
        );
      default:
        return null;
    }
  };

  if (!appliedJobs || appliedJobs.length === 0) {
    return null;
  }

  return (
    <>
      <div className="mb-4">
        <p className="text-xs text-muted-foreground mb-2">{label}</p>
        <div className="flex flex-wrap gap-2">
          {appliedJobs.slice(0, maxVisible).map((job) => (
            <button
              key={job.id}
              onClick={() => handleJobClick(job.id)}
              className="inline-flex items-center gap-1.5 rounded-lg bg-secondary px-3 py-1.5 text-xs font-medium text-foreground hover:bg-primary/20 hover:text-primary border border-border hover:border-primary/50 transition-all cursor-pointer"
            >
              <Briefcase className="h-3 w-3" />
              {job.jobTitle || job.company || "Sin titulo"}
            </button>
          ))}
          {appliedJobs.length > maxVisible && (
            <span className="inline-flex items-center rounded-lg bg-secondary px-3 py-1.5 text-xs text-muted-foreground border border-border">
              +{appliedJobs.length - maxVisible} mas
            </span>
          )}
        </div>
      </div>

      <Dialog open={selectedJobId !== null} onOpenChange={handleClose}>
        <DialogContent
          className="max-w-5xl min-h-[70vh] max-h-[90vh] flex flex-col bg-background border-2 border-border"
          onKeyDown={(e) => {
            if (e.key === "Escape") {
              e.stopPropagation();
            }
          }}
        >
          <DialogHeader className="border-b border-border pb-4">
            <DialogTitle className="flex items-center gap-4">
              <div className="flex h-12 w-12 items-center justify-center rounded-xl bg-primary/20 border border-primary/30">
                <Briefcase className="h-6 w-6 text-primary" />
              </div>
              <div>
                <h2 className="text-xl font-semibold text-foreground">
                  {loading
                    ? "Cargando..."
                    : jobDetail?.jobTitle || "Detalle de Aplicacion"}
                </h2>
                {jobDetail?.company && (
                  <p className="text-sm text-muted-foreground flex items-center gap-1.5 mt-1">
                    <Building2 className="h-3.5 w-3.5" />
                    {jobDetail.company}
                  </p>
                )}
              </div>
              {jobDetail && (
                <div className="ml-auto">
                  {getStatusBadge(jobDetail.status)}
                </div>
              )}
            </DialogTitle>
          </DialogHeader>

          {loading && (
            <div className="flex-1 flex items-center justify-center">
              <div className="text-center">
                <Loader2 className="h-10 w-10 animate-spin text-primary mx-auto mb-3" />
                <p className="text-muted-foreground">Cargando detalles...</p>
              </div>
            </div>
          )}

          {error && (
            <div className="rounded-xl border-2 border-destructive/50 bg-destructive/10 p-6">
              <p className="text-destructive font-medium">{error}</p>
            </div>
          )}

          {jobDetail && !loading && (
            <div className="flex-1 flex flex-col gap-4 overflow-y-auto pt-4">
              {/* Details Grid */}
              <div className="grid grid-cols-3 gap-4">
                <div className="rounded-xl border-2 border-border bg-card p-4">
                  <div className="flex items-center gap-2 text-muted-foreground mb-2">
                    <Briefcase className="h-4 w-4" />
                    <span className="text-xs font-medium uppercase tracking-wide">Configuracion</span>
                  </div>
                  <p className="font-semibold text-foreground">{jobDetail.configurationName}</p>
                </div>
                <div className="rounded-xl border-2 border-border bg-card p-4">
                  <div className="flex items-center gap-2 text-muted-foreground mb-2">
                    <Calendar className="h-4 w-4" />
                    <span className="text-xs font-medium uppercase tracking-wide">Fecha</span>
                  </div>
                  <p className="font-semibold text-foreground">{formatDate(jobDetail.appliedAt)}</p>
                </div>
                <div className="rounded-xl border-2 border-border bg-card p-4 overflow-hidden">
                  <div className="flex items-center gap-2 text-muted-foreground mb-2">
                    <Link2 className="h-4 w-4" />
                    <span className="text-xs font-medium uppercase tracking-wide">URL</span>
                  </div>
                  <a
                    href={jobDetail.url}
                    target="_blank"
                    rel="noopener noreferrer"
                    className="text-sm text-primary hover:underline flex items-center gap-1 font-medium max-w-full"
                    title={jobDetail.url}
                  >
                    <ExternalLink className="h-3.5 w-3.5 flex-shrink-0" />
                    <span className="truncate">{jobDetail.url}</span>
                  </a>
                </div>
              </div>

              {/* Error if present */}
              {jobDetail.error && (
                <div className="rounded-xl border-2 border-destructive/50 bg-destructive/10 p-4">
                  <div className="flex items-center gap-2 text-destructive mb-2">
                    <XCircle className="h-4 w-4" />
                    <span className="text-xs font-medium uppercase tracking-wide">Error</span>
                  </div>
                  <p className="text-destructive">{jobDetail.error}</p>
                </div>
              )}

              {/* Job Description */}
              {jobDetail.jobDescription && (
                <div className="rounded-xl border-2 border-border bg-card">
                  <button
                    onClick={() => setShowDescription(!showDescription)}
                    className="w-full flex items-center justify-between p-4 hover:bg-secondary/50 transition-colors rounded-xl"
                  >
                    <div className="flex items-center gap-3">
                      <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary/20">
                        <FileText className="h-4 w-4 text-primary" />
                      </div>
                      <span className="font-semibold text-foreground">
                        Descripcion del puesto
                      </span>
                    </div>
                    <div className="flex items-center gap-2 text-muted-foreground">
                      <span className="text-xs">{showDescription ? "Ocultar" : "Mostrar"}</span>
                      {showDescription ? (
                        <ChevronUp className="h-5 w-5" />
                      ) : (
                        <ChevronDown className="h-5 w-5" />
                      )}
                    </div>
                  </button>
                  {showDescription && (
                    <div className="px-4 pb-4">
                      <div className="rounded-lg bg-secondary/50 p-4 text-sm text-foreground whitespace-pre-wrap overflow-y-auto max-h-64 border border-border">
                        {jobDetail.jobDescription}
                      </div>
                    </div>
                  )}
                </div>
              )}

              {/* Questions */}
              {jobDetail.questions && jobDetail.questions.length > 0 && (
                <div className="rounded-xl border-2 border-border bg-card flex-1 flex flex-col min-h-0">
                  <div className="flex items-center gap-3 p-4 border-b border-border">
                    <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary/20">
                      <HelpCircle className="h-4 w-4 text-primary" />
                    </div>
                    <span className="font-semibold text-foreground">
                      Preguntas ({jobDetail.questions.length})
                    </span>
                  </div>
                  <div className="p-4 space-y-3 flex-1 overflow-y-auto">
                    {jobDetail.questions.map((question) => (
                      <div
                        key={question.id}
                        className="rounded-lg border-2 border-border bg-secondary/30 p-4 hover:border-primary/30 transition-colors"
                      >
                        <div className="flex items-start justify-between gap-3 mb-2">
                          <p className="font-medium text-foreground">{question.questionText}</p>
                          {getQuestionStatusBadge(question.status)}
                        </div>
                        {question.answer ? (
                          <p className="text-sm text-muted-foreground bg-background/50 rounded-md p-2 border border-border">
                            {question.answer}
                          </p>
                        ) : (
                          <p className="text-sm text-muted-foreground italic">
                            Sin respuesta
                          </p>
                        )}
                      </div>
                    ))}
                  </div>
                </div>
              )}

              {/* Actions */}
              <div className="flex justify-end gap-3 pt-2 border-t border-border">
                <Button
                  variant="outline"
                  onClick={handleClose}
                >
                  Cerrar
                </Button>
                <Button
                  onClick={() => window.open(jobDetail.url, "_blank")}
                >
                  <ExternalLink className="h-4 w-4 mr-2" />
                  Ver en sitio
                </Button>
              </div>
            </div>
          )}
        </DialogContent>
      </Dialog>
    </>
  );
}
