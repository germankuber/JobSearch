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
          <span className="inline-flex items-center gap-1 rounded-full bg-green-500/10 px-3 py-1 text-sm font-medium text-green-500">
            <CheckCircle className="h-4 w-4" />
            Aplicado
          </span>
        );
      case AppliedJobStatus.NeedsAnswers:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-orange-500/10 px-3 py-1 text-sm font-medium text-orange-500">
            <AlertTriangle className="h-4 w-4" />
            Necesita Respuestas
          </span>
        );
      case AppliedJobStatus.AlreadyApplied:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-blue-500/10 px-3 py-1 text-sm font-medium text-blue-500">
            <CheckCircle className="h-4 w-4" />
            Ya Aplicado
          </span>
        );
      case AppliedJobStatus.Error:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-red-500/10 px-3 py-1 text-sm font-medium text-red-500">
            <XCircle className="h-4 w-4" />
            Error
          </span>
        );
      case AppliedJobStatus.NotSupported:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-purple-500/10 px-3 py-1 text-sm font-medium text-purple-500">
            <Ban className="h-4 w-4" />
            No Soportado
          </span>
        );
      default:
        if ((status as unknown as number) === 5) {
          return (
            <span className="inline-flex items-center gap-1 rounded-full bg-gray-500/10 px-3 py-1 text-sm font-medium text-gray-500">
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
          <span className="inline-flex items-center rounded-full bg-green-500/10 px-2 py-0.5 text-xs font-medium text-green-500">
            Respondida
          </span>
        );
      case FormQuestionStatus.Pending:
        return (
          <span className="inline-flex items-center rounded-full bg-orange-500/10 px-2 py-0.5 text-xs font-medium text-orange-500">
            Pendiente
          </span>
        );
      case FormQuestionStatus.Skipped:
        return (
          <span className="inline-flex items-center rounded-full bg-yellow-500/10 px-2 py-0.5 text-xs font-medium text-yellow-500">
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
              className="inline-flex items-center gap-1 rounded-lg bg-muted px-2 py-1 text-xs hover:bg-muted/80 transition-colors cursor-pointer"
            >
              <Briefcase className="h-3 w-3" />
              {job.jobTitle || job.company || "Sin titulo"}
            </button>
          ))}
          {appliedJobs.length > maxVisible && (
            <span className="inline-flex items-center rounded-lg bg-muted px-2 py-1 text-xs text-muted-foreground">
              +{appliedJobs.length - maxVisible} mas
            </span>
          )}
        </div>
      </div>

      <Dialog open={selectedJobId !== null} onOpenChange={handleClose}>
        <DialogContent
          className="max-w-5xl min-h-[70vh] max-h-[90vh] flex flex-col"
          onKeyDown={(e) => {
            if (e.key === "Escape") {
              e.stopPropagation();
            }
          }}
        >
          <DialogHeader>
            <DialogTitle className="flex items-center gap-3">
              <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary/20">
                <Briefcase className="h-4 w-4 text-primary" />
              </div>
              {loading
                ? "Cargando..."
                : jobDetail?.jobTitle || "Detalle de Aplicacion"}
            </DialogTitle>
          </DialogHeader>

          {loading && (
            <div className="flex items-center justify-center py-8">
              <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
            </div>
          )}

          {error && (
            <div className="rounded-lg border border-destructive bg-destructive/10 p-4">
              <p className="text-destructive">{error}</p>
            </div>
          )}

          {jobDetail && !loading && (
            <div className="flex-1 flex flex-col space-y-4 overflow-y-auto">
              {/* Header info */}
              <div className="flex items-center gap-4">
                <p className="text-sm text-muted-foreground">
                  {jobDetail.company || "Sin empresa"}
                </p>
                {getStatusBadge(jobDetail.status)}
              </div>

              {/* Details */}
              <div className="rounded-lg border bg-muted/30 p-4 space-y-3">
                <div className="grid grid-cols-2 gap-3 text-sm">
                  <div>
                    <p className="text-muted-foreground">Configuracion</p>
                    <p className="font-medium">{jobDetail.configurationName}</p>
                  </div>
                  <div>
                    <p className="text-muted-foreground">
                      Fecha de aplicacion
                    </p>
                    <p className="font-medium">
                      {formatDate(jobDetail.appliedAt)}
                    </p>
                  </div>
                </div>
                <div>
                  <p className="text-sm text-muted-foreground">URL</p>
                  <a
                    href={jobDetail.url}
                    target="_blank"
                    rel="noopener noreferrer"
                    className="text-sm text-primary hover:underline break-all inline-flex items-center gap-1"
                  >
                    <ExternalLink className="h-3 w-3" />
                    {jobDetail.url}
                  </a>
                </div>
                {jobDetail.error && (
                  <div>
                    <p className="text-sm text-muted-foreground">Error</p>
                    <p className="text-sm text-destructive">{jobDetail.error}</p>
                  </div>
                )}
              </div>

              {/* Job Description */}
              {jobDetail.jobDescription && (
                <div className="rounded-lg border p-4">
                  <button
                    onClick={() => setShowDescription(!showDescription)}
                    className="w-full flex items-center justify-between"
                  >
                    <div className="flex items-center gap-2">
                      <FileText className="h-4 w-4 text-primary" />
                      <span className="text-sm font-medium">
                        Descripcion del puesto
                      </span>
                    </div>
                    {showDescription ? (
                      <ChevronUp className="h-4 w-4 text-muted-foreground" />
                    ) : (
                      <ChevronDown className="h-4 w-4 text-muted-foreground" />
                    )}
                  </button>
                  {showDescription && (
                    <div className="mt-3 text-sm text-muted-foreground whitespace-pre-wrap overflow-y-auto">
                      {jobDetail.jobDescription}
                    </div>
                  )}
                </div>
              )}

              {/* Questions */}
              {jobDetail.questions && jobDetail.questions.length > 0 && (
                <div className="rounded-lg border p-4 flex-1 flex flex-col min-h-0">
                  <div className="flex items-center gap-2 mb-3">
                    <span className="text-sm font-medium">
                      Preguntas ({jobDetail.questions.length})
                    </span>
                  </div>
                  <div className="space-y-2 flex-1 overflow-y-auto">
                    {jobDetail.questions.map((question) => (
                      <div
                        key={question.id}
                        className="rounded-md border p-3 text-sm"
                      >
                        <div className="flex items-start justify-between gap-2">
                          <p className="font-medium">{question.questionText}</p>
                          {getQuestionStatusBadge(question.status)}
                        </div>
                        {question.answer ? (
                          <p className="text-muted-foreground mt-1">
                            {question.answer}
                          </p>
                        ) : (
                          <p className="text-muted-foreground italic mt-1">
                            Sin respuesta
                          </p>
                        )}
                      </div>
                    ))}
                  </div>
                </div>
              )}

              {/* Actions */}
              <div className="flex justify-end gap-2 pt-2">
                <Button
                  variant="outline"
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
