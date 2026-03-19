import { useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import {
  ArrowLeft,
  Loader2,
  Rss,
  CheckCircle,
  AlertTriangle,
  ExternalLink,
  ChevronLeft,
  ChevronRight,
  Search,
  Heart,
  MessageCircle,
  Share2,
  XCircle,
  Filter,
  SkipForward,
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
import {
  apiClient,
  ProcessedFeedPostDto,
  LinkedInProcessedFeedPostStatus,
  LinkedInFeedActionType,
  ProcessSummaryDto,
} from "@/shared/api";

export function ConfigurationActionsPage() {
  const navigate = useNavigate();
  const { configurationId } = useParams<{ configurationId: string }>();
  const [posts, setPosts] = useState<ProcessedFeedPostDto[]>([]);
  const [processes, setProcesses] = useState<ProcessSummaryDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Pagination
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize] = useState(20);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(0);

  // Filters
  const [statusFilter, setStatusFilter] = useState<string>("all");
  const [processFilter, setProcessFilter] = useState<string>("all");
  const [contentFilter, setContentFilter] = useState("");

  // Fetch processes for the filter dropdown
  useEffect(() => {
    const fetchProcesses = async () => {
      if (!configurationId) return;
      try {
        const response = await apiClient.getProcessesByConfiguration(configurationId);
        setProcesses(response.processes || []);
      } catch (err) {
        console.error("Error fetching processes:", err);
      }
    };
    fetchProcesses();
  }, [configurationId]);

  const fetchPosts = async () => {
    if (!configurationId) return;
    setLoading(true);
    try {
      const status =
        statusFilter && statusFilter !== "all"
          ? (statusFilter as LinkedInProcessedFeedPostStatus)
          : undefined;
      const processId =
        processFilter && processFilter !== "all" ? processFilter : undefined;

      const response = await apiClient.getProcessedFeedPosts(
        configurationId,
        pageNumber,
        pageSize,
        status,
        processId,
        contentFilter || undefined
      );
      setPosts(response.posts || []);
      setTotalCount(response.pagination?.totalCount ?? 0);
      setTotalPages(response.pagination?.totalPages ?? 0);
    } catch (err) {
      setError("Error al cargar las acciones");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchPosts();
  }, [configurationId, pageNumber, statusFilter, processFilter]);

  const handleSearch = () => {
    setPageNumber(1);
    fetchPosts();
  };

  const formatDate = (date: Date | undefined) => {
    if (!date) return "-";
    return new Intl.DateTimeFormat("es-AR", {
      dateStyle: "medium",
      timeStyle: "short",
    }).format(date);
  };

  const getActionIcon = (actionType: LinkedInFeedActionType | undefined) => {
    switch (actionType) {
      case LinkedInFeedActionType.Like:
        return <Heart className="h-3 w-3" />;
      case LinkedInFeedActionType.Comment:
        return <MessageCircle className="h-3 w-3" />;
      case LinkedInFeedActionType.Repost:
      case LinkedInFeedActionType.RepostWithComment:
        return <Share2 className="h-3 w-3" />;
      case LinkedInFeedActionType.Skipped:
        return <SkipForward className="h-3 w-3" />;
      default:
        return null;
    }
  };

  const getActionLabel = (actionType: LinkedInFeedActionType | undefined) => {
    switch (actionType) {
      case LinkedInFeedActionType.Like:
        return "Like";
      case LinkedInFeedActionType.Comment:
        return "Comentario";
      case LinkedInFeedActionType.Repost:
        return "Repost";
      case LinkedInFeedActionType.RepostWithComment:
        return "Repost con comentario";
      case LinkedInFeedActionType.Skipped:
        return "Omitido";
      default:
        return "Accion";
    }
  };

  const getStatusBadge = (status: LinkedInProcessedFeedPostStatus | undefined) => {
    switch (status) {
      case LinkedInProcessedFeedPostStatus.Executed:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-green-500/10 px-2.5 py-0.5 text-xs font-medium text-green-500">
            <CheckCircle className="h-3 w-3" />
            Ejecutado
          </span>
        );
      case LinkedInProcessedFeedPostStatus.Approved:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-green-500/10 px-2.5 py-0.5 text-xs font-medium text-green-500">
            <CheckCircle className="h-3 w-3" />
            Aprobado
          </span>
        );
      case LinkedInProcessedFeedPostStatus.PendingApproval:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-orange-500/10 px-2.5 py-0.5 text-xs font-medium text-orange-500">
            <AlertTriangle className="h-3 w-3" />
            Pendiente
          </span>
        );
      case LinkedInProcessedFeedPostStatus.Rejected:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-red-500/10 px-2.5 py-0.5 text-xs font-medium text-red-500">
            <XCircle className="h-3 w-3" />
            Rechazado
          </span>
        );
      case LinkedInProcessedFeedPostStatus.FilteredByKeywords:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-gray-500/10 px-2.5 py-0.5 text-xs font-medium text-gray-500">
            <Filter className="h-3 w-3" />
            Filtrado (palabras)
          </span>
        );
      case LinkedInProcessedFeedPostStatus.FilteredByAi:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-purple-500/10 px-2.5 py-0.5 text-xs font-medium text-purple-500">
            <Filter className="h-3 w-3" />
            Filtrado (IA)
          </span>
        );
      case LinkedInProcessedFeedPostStatus.EmptyText:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-gray-500/10 px-2.5 py-0.5 text-xs font-medium text-gray-500">
            Sin texto
          </span>
        );
      default:
        return null;
    }
  };

  const truncateText = (text: string | undefined, maxLength: number) => {
    if (!text) return "Sin contenido";
    return text.length > maxLength ? text.substring(0, maxLength) + "..." : text;
  };

  const convertUrnToUrl = (urn: string | undefined) => {
    if (!urn) return "https://www.linkedin.com/feed/";
    return `https://www.linkedin.com/feed/update/${urn}/`;
  };

  const statusOptions = [
    { value: "all", label: "Todos los estados" },
    { value: LinkedInProcessedFeedPostStatus.Executed, label: "Ejecutado" },
    { value: LinkedInProcessedFeedPostStatus.Approved, label: "Aprobado" },
    { value: LinkedInProcessedFeedPostStatus.PendingApproval, label: "Pendiente" },
    { value: LinkedInProcessedFeedPostStatus.Rejected, label: "Rechazado" },
    { value: LinkedInProcessedFeedPostStatus.FilteredByKeywords, label: "Filtrado (palabras)" },
    { value: LinkedInProcessedFeedPostStatus.FilteredByAi, label: "Filtrado (IA)" },
  ];

  const processOptions = [
    { value: "all", label: "Todas las ejecuciones" },
    ...processes.map((p) => ({
      value: p.id || "",
      label: `${formatDate(p.startedAt)}`,
    })),
  ];

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-4">
        <Button variant="ghost" size="icon" onClick={() => navigate(-1)}>
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-orange-500/20">
            <Rss className="h-5 w-5 text-orange-500" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Historial de Acciones</h1>
            <p className="text-sm text-muted-foreground">
              {totalCount} acciones en total
            </p>
          </div>
        </div>
      </div>

      {/* Filters */}
      <div className="flex flex-wrap gap-4 rounded-xl border bg-card p-4">
        <div className="flex-1 min-w-[200px]">
          <label className="text-sm font-medium text-foreground mb-1 block">
            Contenido
          </label>
          <input
            type="text"
            value={contentFilter}
            onChange={(e) => setContentFilter(e.target.value)}
            onKeyDown={(e) => e.key === "Enter" && handleSearch()}
            placeholder="Buscar por contenido del post..."
            className="w-full rounded-lg border border-border bg-input px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:border-orange-500 focus:outline-none focus:ring-2 focus:ring-orange-500/30"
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
        <div className="w-[220px]">
          <label className="text-sm font-medium text-foreground mb-1 block">
            Ejecucion
          </label>
          <SimpleSelect
            options={processOptions}
            value={processFilter}
            onChange={(value) => {
              setProcessFilter(value);
              setPageNumber(1);
            }}
            placeholder="Filtrar por ejecucion"
          />
        </div>
        <div className="flex items-end">
          <Button
            onClick={handleSearch}
            className="bg-orange-500 hover:bg-orange-600"
          >
            <Search className="h-4 w-4 mr-2" />
            Buscar
          </Button>
        </div>
      </div>

      {loading && (
        <div className="flex items-center justify-center py-12">
          <Loader2 className="h-8 w-8 animate-spin text-orange-500" />
        </div>
      )}

      {error && (
        <div className="rounded-xl border border-destructive bg-destructive/10 p-6">
          <p className="text-destructive">{error}</p>
        </div>
      )}

      {!loading && !error && posts.length === 0 && (
        <div className="rounded-xl border bg-card p-6 text-center">
          <p className="text-muted-foreground">
            No hay acciones que coincidan con los filtros.
          </p>
        </div>
      )}

      {!loading && !error && posts.length > 0 && (
        <>
          <div className="rounded-xl border bg-card">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead className="w-[40%]">Post</TableHead>
                  <TableHead>Accion</TableHead>
                  <TableHead>Estado</TableHead>
                  <TableHead>Fecha</TableHead>
                  <TableHead>Ver</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {posts.map((post) => (
                  <TableRow key={post.id}>
                    <TableCell className="font-medium">
                      <span className="line-clamp-2">
                        {truncateText(post.postTextPreview, 100)}
                      </span>
                    </TableCell>
                    <TableCell>
                      <span className="inline-flex items-center gap-1.5 text-muted-foreground">
                        {getActionIcon(post.actionType)}
                        <span className="text-sm">
                          {getActionLabel(post.actionType)}
                        </span>
                      </span>
                    </TableCell>
                    <TableCell>{getStatusBadge(post.status)}</TableCell>
                    <TableCell className="text-muted-foreground">
                      {formatDate(post.createdAt)}
                    </TableCell>
                    <TableCell>
                      <Button
                        variant="ghost"
                        size="icon"
                        onClick={() => window.open(convertUrnToUrl(post.postUrn), "_blank")}
                        title="Abrir post en LinkedIn"
                      >
                        <ExternalLink className="h-4 w-4" />
                      </Button>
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
                Pagina {pageNumber} de {totalPages} ({totalCount} resultados)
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
