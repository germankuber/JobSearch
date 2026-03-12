import { useState, useEffect, useCallback, useRef } from "react";

export enum JobProcessingEventType {
  ProcessStarted = "ProcessStarted",
  JobProcessing = "JobProcessing",
  JobApplied = "JobApplied",
  JobNeedsAnswers = "JobNeedsAnswers",
  JobAlreadyApplied = "JobAlreadyApplied",
  JobSkipped = "JobSkipped",
  JobError = "JobError",
  JobNotSupported = "JobNotSupported",
  PageChanged = "PageChanged",
  ProcessCompleted = "ProcessCompleted",
}

export interface AppliedJobEvent {
  id: string;
  url: string;
  jobTitle?: string;
  company?: string;
  status: string;
  appliedAt: string;
}

export interface JobProcessingEvent {
  type: JobProcessingEventType;
  processId: string;
  appliedJob?: AppliedJobEvent;
  currentPage?: number;
  totalProcessed?: number;
  appliedCount?: number;
  needsAnswersCount?: number;
  skippedCount?: number;
  notSupportedCount?: number;
  message?: string;
  error?: string;
}

interface UseProcessStreamResult {
  events: JobProcessingEvent[];
  appliedJobs: AppliedJobEvent[];
  isConnected: boolean;
  isCompleted: boolean;
  error: string | null;
  stats: {
    totalProcessed: number;
    appliedCount: number;
    needsAnswersCount: number;
    skippedCount: number;
    notSupportedCount: number;
    currentPage: number;
  };
}

export function useProcessStream(processId: string | undefined): UseProcessStreamResult {
  const [events, setEvents] = useState<JobProcessingEvent[]>([]);
  const [appliedJobs, setAppliedJobs] = useState<AppliedJobEvent[]>([]);
  const [isConnected, setIsConnected] = useState(false);
  const [isCompleted, setIsCompleted] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [stats, setStats] = useState({
    totalProcessed: 0,
    appliedCount: 0,
    needsAnswersCount: 0,
    skippedCount: 0,
    notSupportedCount: 0,
    currentPage: 1,
  });

  const eventSourceRef = useRef<EventSource | null>(null);

  const handleEvent = useCallback((event: JobProcessingEvent) => {
    setEvents((prev) => [...prev, event]);

    // Update stats from event
    setStats({
      totalProcessed: event.totalProcessed ?? 0,
      appliedCount: event.appliedCount ?? 0,
      needsAnswersCount: event.needsAnswersCount ?? 0,
      skippedCount: event.skippedCount ?? 0,
      notSupportedCount: event.notSupportedCount ?? 0,
      currentPage: event.currentPage ?? 1,
    });

    // If this event has an applied job, add it to the list
    if (event.appliedJob) {
      setAppliedJobs((prev) => [...prev, event.appliedJob!]);
    }

    // Check if process completed
    if (event.type === JobProcessingEventType.ProcessCompleted) {
      setIsCompleted(true);
    }
  }, []);

  useEffect(() => {
    if (!processId) return;

    const eventSource = new EventSource(`/api/processes/${processId}/stream`);
    eventSourceRef.current = eventSource;

    eventSource.onopen = () => {
      setIsConnected(true);
      setError(null);
    };

    eventSource.onmessage = (event) => {
      try {
        const data = JSON.parse(event.data) as JobProcessingEvent;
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
    appliedJobs,
    isConnected,
    isCompleted,
    error,
    stats,
  };
}
