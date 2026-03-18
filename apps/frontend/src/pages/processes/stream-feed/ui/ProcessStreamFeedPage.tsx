import { useNavigate, useParams } from "react-router-dom";
import { useMemo } from "react";
import {
  ArrowLeft,
  Loader2,
  CheckCircle,
  AlertTriangle,
  XCircle,
  ExternalLink,
  Wifi,
  WifiOff,
  Clock,
  Rss,
  Heart,
  MessageCircle,
  Share2,
  ThumbsUp,
} from "lucide-react";
import {
  Button,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/shared/ui";
import {
  useFeedProcessStream,
  FeedProcessingEventType,
  FeedPostEvent,
  LinkedInFeedActionType,
  LinkedInProcessedFeedPostStatus,
} from "@/shared/hooks";

export function ProcessStreamFeedPage() {
  const navigate = useNavigate();
  const { processId } = useParams<{ processId: string }>();

  const { feedPosts, isConnected, isCompleted, error, stats, events } =
    useFeedProcessStream(processId);

  // Calculate action counts from feedPosts
  const actionCounts = useMemo(() => {
    const executedPosts = feedPosts.filter(
      (p) => p.status === LinkedInProcessedFeedPostStatus.Executed
    );
    return {
      likes: executedPosts.filter((p) => p.actionType === LinkedInFeedActionType.Like).length,
      comments: executedPosts.filter((p) => p.actionType === LinkedInFeedActionType.Comment).length,
      shares: executedPosts.filter(
        (p) => p.actionType === LinkedInFeedActionType.Repost ||
               p.actionType === LinkedInFeedActionType.RepostWithComment
      ).length,
    };
  }, [feedPosts]);

  const getLastEventMessage = () => {
    if (events.length === 0) return "Esperando eventos...";
    const lastEvent = events[events.length - 1];
    return lastEvent.message || getEventTypeMessage(lastEvent.type);
  };

  const getEventTypeMessage = (type: FeedProcessingEventType) => {
    switch (type) {
      case FeedProcessingEventType.ProcessStarted:
        return "Proceso iniciado";
      case FeedProcessingEventType.PostExecuted:
        return "Accion ejecutada";
      case FeedProcessingEventType.PostPendingApproval:
        return "Pendiente de aprobacion";
      case FeedProcessingEventType.PostSkipped:
        return "Post omitido";
      case FeedProcessingEventType.PostError:
        return "Error en la accion";
      case FeedProcessingEventType.Scrolling:
        return "Haciendo scroll...";
      case FeedProcessingEventType.PostProcessing:
        return "Procesando post...";
      case FeedProcessingEventType.ProcessCompleted:
        return "Proceso completado";
      default:
        return "Procesando feed...";
    }
  };

  const getActionIcon = (actionType: LinkedInFeedActionType) => {
    switch (actionType) {
      case LinkedInFeedActionType.Like:
        return <Heart className="h-3 w-3" />;
      case LinkedInFeedActionType.Comment:
        return <MessageCircle className="h-3 w-3" />;
      case LinkedInFeedActionType.Repost:
      case LinkedInFeedActionType.RepostWithComment:
        return <Share2 className="h-3 w-3" />;
      default:
        return null;
    }
  };

  const getActionLabel = (actionType: LinkedInFeedActionType) => {
    switch (actionType) {
      case LinkedInFeedActionType.Like:
        return "Like";
      case LinkedInFeedActionType.Comment:
        return "Comment";
      case LinkedInFeedActionType.Repost:
        return "Repost";
      case LinkedInFeedActionType.RepostWithComment:
        return "Repost con comentario";
      default:
        return actionType;
    }
  };

  const getStatusBadge = (status: LinkedInProcessedFeedPostStatus) => {
    switch (status) {
      case LinkedInProcessedFeedPostStatus.Executed:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-green-500/10 px-2.5 py-0.5 text-xs font-medium text-green-500">
            <CheckCircle className="h-3 w-3" />
            Ejecutado
          </span>
        );
      case LinkedInProcessedFeedPostStatus.PendingApproval:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-orange-500/10 px-2.5 py-0.5 text-xs font-medium text-orange-500">
            <AlertTriangle className="h-3 w-3" />
            Pendiente Aprobacion
          </span>
        );
      case LinkedInProcessedFeedPostStatus.Approved:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-green-500/10 px-2.5 py-0.5 text-xs font-medium text-green-500">
            <CheckCircle className="h-3 w-3" />
            Aprobado
          </span>
        );
      case LinkedInProcessedFeedPostStatus.Rejected:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-red-500/10 px-2.5 py-0.5 text-xs font-medium text-red-500">
            <XCircle className="h-3 w-3" />
            Rechazado
          </span>
        );
      default:
        return null;
    }
  };

  const formatDate = (date: string | undefined) => {
    if (!date) return "-";
    return new Intl.DateTimeFormat("es-AR", {
      dateStyle: "medium",
      timeStyle: "short",
    }).format(new Date(date));
  };

  const truncateText = (text: string | undefined, maxLength: number) => {
    if (!text) return "Sin contenido";
    return text.length > maxLength ? text.substring(0, maxLength) + "..." : text;
  };

  const getPostUrl = (postUrn: string) => {
    if (!postUrn) return "https://www.linkedin.com/feed/";
    return `https://www.linkedin.com/feed/update/${postUrn}/`;
  };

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
            <h1 className="text-2xl font-bold">Feed en Vivo</h1>
            <p className="text-sm text-muted-foreground">
              {getLastEventMessage()}
            </p>
          </div>
        </div>
        <div className="ml-auto flex items-center gap-2">
          {isConnected ? (
            <span className="inline-flex items-center gap-1 rounded-full bg-green-500/10 px-3 py-1 text-sm font-medium text-green-500">
              <Wifi className="h-4 w-4" />
              Conectado
            </span>
          ) : isCompleted ? (
            <span className="inline-flex items-center gap-1 rounded-full bg-blue-500/10 px-3 py-1 text-sm font-medium text-blue-500">
              <CheckCircle className="h-4 w-4" />
              Completado
            </span>
          ) : (
            <span className="inline-flex items-center gap-1 rounded-full bg-orange-500/10 px-3 py-1 text-sm font-medium text-orange-500">
              <WifiOff className="h-4 w-4" />
              Desconectado
            </span>
          )}
        </div>
      </div>

      {/* Stats Cards */}
      <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-6 gap-4">
        <div className="rounded-xl border bg-card p-4">
          <div className="flex items-center gap-2 text-muted-foreground mb-1">
            <Clock className="h-4 w-4" />
            <span className="text-sm">Procesados</span>
          </div>
          <p className="text-2xl font-bold">{stats.totalProcessed}</p>
        </div>
        <div className="rounded-xl border bg-card p-4">
          <div className="flex items-center gap-2 text-green-500 mb-1">
            <CheckCircle className="h-4 w-4" />
            <span className="text-sm">Ejecutados</span>
          </div>
          <p className="text-2xl font-bold text-green-500">
            {stats.executedCount}
          </p>
        </div>
        <div className="rounded-xl border bg-card p-4">
          <div className="flex items-center gap-2 text-orange-500 mb-1">
            <AlertTriangle className="h-4 w-4" />
            <span className="text-sm">Pendientes</span>
          </div>
          <p className="text-2xl font-bold text-orange-500">
            {stats.pendingApprovalCount}
          </p>
        </div>
        <div className="rounded-xl border bg-card p-4">
          <div className="flex items-center gap-2 text-blue-500 mb-1">
            <ThumbsUp className="h-4 w-4" />
            <span className="text-sm">Me Gusta</span>
          </div>
          <p className="text-2xl font-bold text-blue-500">{actionCounts.likes}</p>
        </div>
        <div className="rounded-xl border bg-card p-4">
          <div className="flex items-center gap-2 text-emerald-500 mb-1">
            <MessageCircle className="h-4 w-4" />
            <span className="text-sm">Comentarios</span>
          </div>
          <p className="text-2xl font-bold text-emerald-500">{actionCounts.comments}</p>
        </div>
        <div className="rounded-xl border bg-card p-4">
          <div className="flex items-center gap-2 text-purple-500 mb-1">
            <Share2 className="h-4 w-4" />
            <span className="text-sm">Compartidos</span>
          </div>
          <p className="text-2xl font-bold text-purple-500">{actionCounts.shares}</p>
        </div>
      </div>

      {error && (
        <div className="rounded-xl border border-destructive bg-destructive/10 p-6">
          <p className="text-destructive">{error}</p>
        </div>
      )}

      {/* Loading state when no posts yet */}
      {!isCompleted && feedPosts.length === 0 && (
        <div className="flex flex-col items-center justify-center py-12 gap-4">
          <Loader2 className="h-8 w-8 animate-spin text-orange-500" />
          <p className="text-muted-foreground">
            Esperando posts procesados...
          </p>
        </div>
      )}

      {/* Posts Table */}
      {feedPosts.length > 0 && (
        <div className="rounded-xl border bg-card">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead className="w-[50%]">Post</TableHead>
                <TableHead>Accion</TableHead>
                <TableHead>Estado</TableHead>
                <TableHead>Fecha</TableHead>
                <TableHead>Ver</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {[...feedPosts].reverse().map((post: FeedPostEvent) => (
                <TableRow key={post.id} className="animate-in fade-in duration-300">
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
                    {formatDate(post.processedAt)}
                  </TableCell>
                  <TableCell>
                    <Button
                      variant="ghost"
                      size="icon"
                      onClick={() => window.open(getPostUrl(post.postUrn), "_blank")}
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
      )}

      {/* Completed state */}
      {isCompleted && feedPosts.length === 0 && (
        <div className="rounded-xl border bg-card p-6 text-center">
          <CheckCircle className="h-12 w-12 text-green-500 mx-auto mb-4" />
          <p className="text-lg font-medium">Proceso completado</p>
          <p className="text-muted-foreground">
            No se encontraron posts que coincidan con los filtros.
          </p>
        </div>
      )}
    </div>
  );
}
