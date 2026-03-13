import { useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import {
  ArrowLeft,
  Loader2,
  Briefcase,
  CheckCircle,
  XCircle,
  AlertTriangle,
  ExternalLink,
  ChevronLeft,
  ChevronRight,
  Search,
  Ban,
  Eye,
} from "lucide-react";
import {
  Button,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
  SimpleSelect,
} from "@/shared/ui";
import { apiClient, AppliedJobDto, AppliedJobStatus } from "@/shared/api";

export function ProcessAppliedJobsPage() {
  const navigate = useNavigate();
  const { processId } = useParams<{ processId: string }>();
  const [appliedJobs, setAppliedJobs] = useState<AppliedJobDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Pagination
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize] = useState(10);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(0);

  // Filters
  const [statusFilter, setStatusFilter] = useState<string>("all");
  const [jobTitleFilter, setJobTitleFilter] = useState("");
  const [companyFilter, setCompanyFilter] = useState("");

  const fetchAppliedJobs = async () => {
    if (!processId) return;
    setLoading(true);
    try {
      const status = statusFilter && statusFilter !== "all" ? (parseInt(statusFilter) as unknown as AppliedJobStatus) : undefined;
      const response = await apiClient.getAppliedJobsByProcess(
        processId,
        pageNumber,
        pageSize,
        status,
        jobTitleFilter || undefined,
        companyFilter || undefined
      );
      setAppliedJobs(response.appliedJobs || []);
      setTotalCount(response.pagination?.totalCount ?? 0);
      setTotalPages(response.pagination?.totalPages ?? 0);
    } catch (err) {
      setError("Error al cargar las aplicaciones");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchAppliedJobs();
  }, [processId, pageNumber, statusFilter]);

  const handleSearch = () => {
    setPageNumber(1);
    fetchAppliedJobs();
  };

  const formatDate = (date: Date | undefined) => {
    if (!date) return "-";
    return new Intl.DateTimeFormat("es-AR", {
      dateStyle: "medium",
      timeStyle: "short",
    }).format(date);
  };

  const getStatusBadge = (status: AppliedJobStatus | undefined) => {
    switch (status) {
      case AppliedJobStatus.Applied:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-green-500/10 px-2.5 py-0.5 text-xs font-medium text-green-500">
            <CheckCircle className="h-3 w-3" />
            Aplicado
          </span>
        );
      case AppliedJobStatus.NeedsAnswers:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-orange-500/10 px-2.5 py-0.5 text-xs font-medium text-orange-500">
            <AlertTriangle className="h-3 w-3" />
            Necesita Respuestas
          </span>
        );
      case AppliedJobStatus.AlreadyApplied:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-blue-500/10 px-2.5 py-0.5 text-xs font-medium text-blue-500">
            <CheckCircle className="h-3 w-3" />
            Ya Aplicado
          </span>
        );
      case AppliedJobStatus.Error:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-red-500/10 px-2.5 py-0.5 text-xs font-medium text-red-500">
            <XCircle className="h-3 w-3" />
            Error
          </span>
        );
      case AppliedJobStatus.NotSupported:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-purple-500/10 px-2.5 py-0.5 text-xs font-medium text-purple-500">
            <Ban className="h-3 w-3" />
            No Soportado
          </span>
        );
      default:
        // Handle Cancelled status (value 5) - will be available after proxy regeneration
        if ((status as unknown as number) === 5) {
          return (
            <span className="inline-flex items-center gap-1 rounded-full bg-gray-500/10 px-2.5 py-0.5 text-xs font-medium text-gray-500">
              <Ban className="h-3 w-3" />
              Cancelado
            </span>
          );
        }
        return null;
    }
  };

  const statusOptions = [
    { value: "all", label: "Todos los estados" },
    { value: String(AppliedJobStatus.Applied), label: "Aplicado" },
    { value: String(AppliedJobStatus.NeedsAnswers), label: "Necesita Respuestas" },
    { value: String(AppliedJobStatus.AlreadyApplied), label: "Ya Aplicado" },
    { value: String(AppliedJobStatus.Error), label: "Error" },
    { value: String(AppliedJobStatus.NotSupported), label: "No Soportado" },
    { value: "5", label: "Cancelado" },
  ];

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-4">
        <Button
          variant="ghost"
          size="icon"
          onClick={() => navigate(-1)}
        >
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/20">
            <Briefcase className="h-5 w-5 text-primary" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Aplicaciones del Proceso</h1>
            <p className="text-sm text-muted-foreground">
              {totalCount} aplicaciones en total
            </p>
          </div>
        </div>
      </div>

      {/* Filters */}
      <div className="flex flex-wrap gap-4 rounded-xl border bg-card p-4">
        <div className="flex-1 min-w-[200px]">
          <label className="text-sm font-medium text-foreground mb-1 block">
            Puesto
          </label>
          <input
            type="text"
            value={jobTitleFilter}
            onChange={(e) => setJobTitleFilter(e.target.value)}
            onKeyDown={(e) => e.key === "Enter" && handleSearch()}
            placeholder="Buscar por puesto..."
            className="w-full rounded-lg border border-border bg-input px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30"
          />
        </div>
        <div className="flex-1 min-w-[200px]">
          <label className="text-sm font-medium text-foreground mb-1 block">
            Empresa
          </label>
          <input
            type="text"
            value={companyFilter}
            onChange={(e) => setCompanyFilter(e.target.value)}
            onKeyDown={(e) => e.key === "Enter" && handleSearch()}
            placeholder="Buscar por empresa..."
            className="w-full rounded-lg border border-border bg-input px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30"
          />
        </div>
        <div className="w-[200px]">
          <label className="text-sm font-medium text-foreground mb-1 block">
            Estado
          </label>
          <SimpleSelect
            options={statusOptions}
            value={statusFilter}
            onChange={(value) => {
              setStatusFilter(value);
              setPageNumber(1);
            }}
            placeholder="Filtrar por estado"
          />
        </div>
        <div className="flex items-end">
          <Button onClick={handleSearch}>
            <Search className="h-4 w-4 mr-2" />
            Buscar
          </Button>
        </div>
      </div>

      {loading && (
        <div className="flex items-center justify-center py-12">
          <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
        </div>
      )}

      {error && (
        <div className="rounded-xl border border-destructive bg-destructive/10 p-6">
          <p className="text-destructive">{error}</p>
        </div>
      )}

      {!loading && !error && appliedJobs.length === 0 && (
        <div className="rounded-xl border bg-card p-6 text-center">
          <p className="text-muted-foreground">
            No hay aplicaciones que coincidan con los filtros.
          </p>
        </div>
      )}

      {!loading && !error && appliedJobs.length > 0 && (
        <>
          <div className="rounded-xl border bg-card">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Puesto</TableHead>
                  <TableHead>Empresa</TableHead>
                  <TableHead>Estado</TableHead>
                  <TableHead>Fecha</TableHead>
                  <TableHead className="text-center">Preguntas</TableHead>
                  <TableHead>Acciones</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {appliedJobs.map((job) => (
                  <TableRow key={job.id}>
                    <TableCell className="font-medium">
                      {job.jobTitle || "Sin título"}
                    </TableCell>
                    <TableCell className="text-muted-foreground">
                      {job.company || "Sin empresa"}
                    </TableCell>
                    <TableCell>{getStatusBadge(job.status)}</TableCell>
                    <TableCell className="text-muted-foreground">
                      {formatDate(job.appliedAt)}
                    </TableCell>
                    <TableCell className="text-center">
                      {(job.totalQuestionsCount ?? 0) > 0 ? (
                        <div className="flex items-center justify-center gap-2">
                          <span className="inline-flex items-center rounded-full bg-green-500/10 px-2 py-0.5 text-xs font-medium text-green-500">
                            {job.answeredQuestionsCount ?? 0} resp
                          </span>
                          {(job.pendingQuestionsCount ?? 0) > 0 && (
                            <span className="inline-flex items-center rounded-full bg-orange-500/10 px-2 py-0.5 text-xs font-medium text-orange-500">
                              {job.pendingQuestionsCount} pend
                            </span>
                          )}
                        </div>
                      ) : (
                        <span className="text-muted-foreground">-</span>
                      )}
                    </TableCell>
                    <TableCell>
                      <div className="flex gap-1">
                        <Button
                          variant="ghost"
                          size="icon"
                          onClick={() => navigate(`/applied-jobs/${job.id}`)}
                          title="Ver detalle"
                        >
                          <Eye className="h-4 w-4" />
                        </Button>
                        <Button
                          variant="ghost"
                          size="icon"
                          onClick={() => window.open(job.url, "_blank")}
                          title="Abrir en sitio"
                        >
                          <ExternalLink className="h-4 w-4" />
                        </Button>
                      </div>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>

          {/* Pagination */}
          {totalPages > 1 && (
            <div className="flex items-center justify-between">
              <p className="text-sm text-muted-foreground">
                Página {pageNumber} de {totalPages} ({totalCount} resultados)
              </p>
              <div className="flex gap-2">
                <Button
                  variant="outline"
                  size="sm"
                  onClick={() => setPageNumber((p) => Math.max(1, p - 1))}
                  disabled={pageNumber === 1}
                >
                  <ChevronLeft className="h-4 w-4" />
                  Anterior
                </Button>
                <Button
                  variant="outline"
                  size="sm"
                  onClick={() => setPageNumber((p) => Math.min(totalPages, p + 1))}
                  disabled={pageNumber === totalPages}
                >
                  Siguiente
                  <ChevronRight className="h-4 w-4" />
                </Button>
              </div>
            </div>
          )}
        </>
      )}
    </div>
  );
}
