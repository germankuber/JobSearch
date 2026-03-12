import { useState, useEffect, useCallback, useRef } from "react";

export enum FeedProcessingEventType {
  ProcessStarted = "ProcessStarted",
  PostProcessing = "PostProcessing",
  PostExecuted = "PostExecuted",
  PostPendingApproval = "PostPendingApproval",
  PostSkipped = "PostSkipped",
  PostError = "PostError",
  Scrolling = "Scrolling",
  ProcessCompleted = "ProcessCompleted",
}

export enum LinkedInFeedActionType {
  Like = "Like",
  Comment = "Comment",
  Repost = "Repost",
  RepostWithComment = "RepostWithComment",
}

export enum LinkedInProcessedFeedPostStatus {
  Executed = "Executed",
  PendingApproval = "PendingApproval",
  Approved = "Approved",
  Rejected = "Rejected",
}

export interface FeedPostEvent {
  id: string;
  postUrn: string;
  postTextPreview?: string;
  actionType: LinkedInFeedActionType;
  status: LinkedInProcessedFeedPostStatus;
  processedAt: string;
}

export interface FeedProcessingEvent {
  type: FeedProcessingEventType;
  processId: string;
  feedPost?: FeedPostEvent;
  currentScroll?: number;
  totalProcessed?: number;
  executedCount?: number;
  pendingApprovalCount?: number;
  skippedCount?: number;
  message?: string;
  error?: string;
}

interface UseFeedProcessStreamResult {
  events: FeedProcessingEvent[];
  feedPosts: FeedPostEvent[];
  isConnected: boolean;
  isCompleted: boolean;
  error: string | null;
  stats: {
    totalProcessed: number;
    executedCount: number;
    pendingApprovalCount: number;
    skippedCount: number;
    currentScroll: number;
  };
}

export function useFeedProcessStream(processId: string | undefined): UseFeedProcessStreamResult {
  const [events, setEvents] = useState<FeedProcessingEvent[]>([]);
  const [feedPosts, setFeedPosts] = useState<FeedPostEvent[]>([]);
  const [isConnected, setIsConnected] = useState(false);
  const [isCompleted, setIsCompleted] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [stats, setStats] = useState({
    totalProcessed: 0,
    executedCount: 0,
    pendingApprovalCount: 0,
    skippedCount: 0,
    currentScroll: 0,
  });

  const eventSourceRef = useRef<EventSource | null>(null);

  const handleEvent = useCallback((event: FeedProcessingEvent) => {
    setEvents((prev) => [...prev, event]);

    // Update stats from event
    setStats((prev) => ({
      totalProcessed: event.totalProcessed ?? prev.totalProcessed,
      executedCount: event.executedCount ?? prev.executedCount,
      pendingApprovalCount: event.pendingApprovalCount ?? prev.pendingApprovalCount,
      skippedCount: event.skippedCount ?? prev.skippedCount,
      currentScroll: event.currentScroll ?? prev.currentScroll,
    }));

    // If this event has a feed post, add it to the list
    if (event.feedPost) {
      setFeedPosts((prev) => [...prev, event.feedPost!]);
    }

    // Check if process completed
    if (event.type === FeedProcessingEventType.ProcessCompleted) {
      setIsCompleted(true);
    }
  }, []);

  useEffect(() => {
    if (!processId) return;

    const eventSource = new EventSource(`/api/processes/${processId}/stream-feed`);
    eventSourceRef.current = eventSource;

    eventSource.onopen = () => {
      setIsConnected(true);
      setError(null);
    };

    eventSource.onmessage = (event) => {
      try {
        const data = JSON.parse(event.data) as FeedProcessingEvent;
        handleEvent(data);
      } catch (e) {
        console.error("Failed to parse SSE event:", e);
      }
    };

    eventSource.onerror = () => {
      setIsConnected(false);
      if (!isCompleted) {
        setError("Connection lost");
      }
      eventSource.close();
    };

    return () => {
      eventSource.close();
      eventSourceRef.current = null;
    };
  }, [processId, handleEvent, isCompleted]);

  return {
    events,
    feedPosts,
    isConnected,
    isCompleted,
    error,
    stats,
  };
}
