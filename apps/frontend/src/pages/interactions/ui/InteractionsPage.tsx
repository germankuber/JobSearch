import { useState, useEffect } from "react";
import { Loader2, Users, ThumbsUp, MessageSquare, Share2, Clock, ExternalLink, ChevronDown, ChevronUp } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, AuthorSummaryDto, AuthorActionDto, LinkedInFeedActionType } from "@/shared/api";

function formatTimeAgo(date: Date): string {
  const now = new Date();
  const diffMs = now.getTime() - date.getTime();
  const diffMins = Math.floor(diffMs / 60000);
  const diffHours = Math.floor(diffMins / 60);
  const diffDays = Math.floor(diffHours / 24);

  if (diffMins < 1) return "ahora";
  if (diffMins < 60) return `hace ${diffMins}m`;
  if (diffHours < 24) return `hace ${diffHours}h`;
  if (diffDays < 7) return `hace ${diffDays}d`;
  return date.toLocaleDateString();
}

function getActionIcon(actionType: LinkedInFeedActionType) {
  switch (actionType) {
    case LinkedInFeedActionType.Like:
      return <ThumbsUp className="h-4 w-4 text-blue-500" />;
    case LinkedInFeedActionType.Comment:
      return <MessageSquare className="h-4 w-4 text-green-500" />;
    case LinkedInFeedActionType.Repost:
    case LinkedInFeedActionType.RepostWithComment:
      return <Share2 className="h-4 w-4 text-purple-500" />;
    default:
      return null;
  }
}

function getActionLabel(actionType: LinkedInFeedActionType): string {
  switch (actionType) {
    case LinkedInFeedActionType.Like:
      return "Like";
    case LinkedInFeedActionType.Comment:
      return "Comentario";
    case LinkedInFeedActionType.Repost:
      return "Compartido";
    case LinkedInFeedActionType.RepostWithComment:
      return "Compartido+";
    default:
      return actionType;
  }
}

function AuthorCard({ author, expanded, onToggle }: {
  author: AuthorSummaryDto;
  expanded: boolean;
  onToggle: () => void;
}) {
  const linkedInUrl = author.authorUrn
    ? `https://www.linkedin.com/in/${author.authorUrn}/`
    : null;

  return (
    <div className="rounded-xl border bg-card overflow-hidden">
      <div
        className="p-4 cursor-pointer hover:bg-muted/50 transition-colors"
        onClick={onToggle}
      >
        <div className="flex items-start justify-between">
          <div className="flex items-center gap-3">
            <div className="flex h-10 w-10 items-center justify-center rounded-full bg-primary/10 text-primary font-semibold">
              {(author.authorName?.[0] || author.authorUrn?.[0] || "?").toUpperCase()}
            </div>
            <div>
              <div className="flex items-center gap-2">
                <h3 className="font-semibold">
                  {author.authorName || author.authorUrn || "Desconocido"}
                </h3>
                {linkedInUrl && (
                  <a
                    href={linkedInUrl}
                    target="_blank"
                    rel="noopener noreferrer"
                    onClick={(e) => e.stopPropagation()}
                    className="text-muted-foreground hover:text-primary"
                  >
                    <ExternalLink className="h-3.5 w-3.5" />
                  </a>
                )}
              </div>
              <p className="text-sm text-muted-foreground">
                @{author.authorUrn}
              </p>
            </div>
          </div>
          <div className="flex items-center gap-4">
            <div className="flex items-center gap-3 text-sm">
              {(author.likeCount ?? 0) > 0 && (
                <span className="flex items-center gap-1 text-blue-500">
                  <ThumbsUp className="h-4 w-4" />
                  {author.likeCount}
                </span>
              )}
              {(author.commentCount ?? 0) > 0 && (
                <span className="flex items-center gap-1 text-green-500">
                  <MessageSquare className="h-4 w-4" />
                  {author.commentCount}
                </span>
              )}
              {(author.shareCount ?? 0) > 0 && (
                <span className="flex items-center gap-1 text-purple-500">
                  <Share2 className="h-4 w-4" />
                  {author.shareCount}
                </span>
              )}
            </div>
            <div className="flex items-center gap-2 text-sm text-muted-foreground">
              <Clock className="h-4 w-4" />
              {author.lastInteractionAt ? formatTimeAgo(new Date(author.lastInteractionAt)) : "-"}
            </div>
            {expanded ? (
              <ChevronUp className="h-5 w-5 text-muted-foreground" />
            ) : (
              <ChevronDown className="h-5 w-5 text-muted-foreground" />
            )}
          </div>
        </div>
      </div>

      {expanded && author.recentActions && author.recentActions.length > 0 && (
        <div className="border-t bg-muted/30 p-4">
          <h4 className="text-sm font-medium mb-3">Interacciones recientes</h4>
          <div className="space-y-2">
            {author.recentActions.map((action) => (
              <div
                key={action.id}
                className="flex items-center justify-between rounded-lg bg-background p-3 text-sm"
              >
                <div className="flex items-center gap-3">
                  {action.actionType && getActionIcon(action.actionType)}
                  <span>{action.actionType ? getActionLabel(action.actionType) : "-"}</span>
                  {action.configurationName && (
                    <span className="text-xs text-muted-foreground bg-muted px-2 py-0.5 rounded">
                      {action.configurationName}
                    </span>
                  )}
                </div>
                <span className="text-muted-foreground">
                  {action.performedAt ? formatTimeAgo(new Date(action.performedAt)) : "-"}
                </span>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}

function RecentActionRow({ action }: { action: AuthorActionDto }) {
  const linkedInUrl = action.authorUrn
    ? `https://www.linkedin.com/in/${action.authorUrn}/`
    : null;

  return (
    <div className="flex items-center justify-between rounded-lg border bg-card p-4">
      <div className="flex items-center gap-4">
        {action.actionType && getActionIcon(action.actionType)}
        <div>
          <div className="flex items-center gap-2">
            <span className="font-medium">
              {action.authorName || action.authorUrn || "Desconocido"}
            </span>
            {linkedInUrl && (
              <a
                href={linkedInUrl}
                target="_blank"
                rel="noopener noreferrer"
                className="text-muted-foreground hover:text-primary"
              >
                <ExternalLink className="h-3.5 w-3.5" />
              </a>
            )}
          </div>
          <p className="text-sm text-muted-foreground">
            {action.actionType ? getActionLabel(action.actionType) : "-"}
            {action.configurationName && ` - ${action.configurationName}`}
          </p>
        </div>
      </div>
      <span className="text-sm text-muted-foreground">
        {action.performedAt ? formatTimeAgo(new Date(action.performedAt)) : "-"}
      </span>
    </div>
  );
}

export function InteractionsPage() {
  const [loading, setLoading] = useState(true);
  const [actions, setActions] = useState<AuthorActionDto[]>([]);
  const [authorSummaries, setAuthorSummaries] = useState<AuthorSummaryDto[]>([]);
  const [expandedAuthors, setExpandedAuthors] = useState<Set<string>>(new Set());
  const [view, setView] = useState<"authors" | "timeline">("authors");
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);

  useEffect(() => {
    loadData();
  }, [page]);

  const loadData = async () => {
    setLoading(true);
    try {
      const response = await apiClient.getAuthorActions(undefined, page, 50);
      setActions(response.actions || []);
      setAuthorSummaries(response.authorSummaries || []);
      setTotalPages(response.totalPages || 1);
    } catch (err) {
      console.error("Error loading interactions:", err);
    } finally {
      setLoading(false);
    }
  };

  const toggleAuthor = (authorUrn: string) => {
    setExpandedAuthors(prev => {
      const next = new Set(prev);
      if (next.has(authorUrn)) {
        next.delete(authorUrn);
      } else {
        next.add(authorUrn);
      }
      return next;
    });
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center py-12">
        <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-indigo-500/20">
            <Users className="h-5 w-5 text-indigo-500" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Interacciones</h1>
            <p className="text-sm text-muted-foreground">
              Historial de interacciones con autores de LinkedIn
            </p>
          </div>
        </div>

        <div className="flex items-center gap-2">
          <Button
            variant={view === "authors" ? "default" : "outline"}
            size="sm"
            onClick={() => setView("authors")}
          >
            <Users className="h-4 w-4 mr-2" />
            Por Autor
          </Button>
          <Button
            variant={view === "timeline" ? "default" : "outline"}
            size="sm"
            onClick={() => setView("timeline")}
          >
            <Clock className="h-4 w-4 mr-2" />
            Timeline
          </Button>
        </div>
      </div>

      {authorSummaries.length === 0 && actions.length === 0 ? (
        <div className="rounded-xl border bg-card p-12 text-center">
          <Users className="h-12 w-12 mx-auto text-muted-foreground mb-4" />
          <h3 className="text-lg font-semibold mb-2">Sin interacciones</h3>
          <p className="text-muted-foreground">
            Todavia no hay interacciones registradas. Las interacciones apareceran aqui
            cuando el sistema interactue con posts de LinkedIn.
          </p>
        </div>
      ) : view === "authors" ? (
        <div className="space-y-4">
          {authorSummaries.map((author) => (
            <AuthorCard
              key={author.authorUrn}
              author={author}
              expanded={expandedAuthors.has(author.authorUrn || "")}
              onToggle={() => toggleAuthor(author.authorUrn || "")}
            />
          ))}
        </div>
      ) : (
        <div className="space-y-3">
          {actions.map((action) => (
            <RecentActionRow key={action.id} action={action} />
          ))}

          {totalPages > 1 && (
            <div className="flex items-center justify-center gap-2 mt-6">
              <Button
                variant="outline"
                size="sm"
                disabled={page <= 1}
                onClick={() => setPage(p => p - 1)}
              >
                Anterior
              </Button>
              <span className="text-sm text-muted-foreground">
                Pagina {page} de {totalPages}
              </span>
              <Button
                variant="outline"
                size="sm"
                disabled={page >= totalPages}
                onClick={() => setPage(p => p + 1)}
              >
                Siguiente
              </Button>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
