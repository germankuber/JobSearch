import { useState, useEffect, useCallback } from 'react';
import { JobSearchApiClient, GetHelloResponse } from '@/services/api/JobSearchApiClient';

interface UseHelloWorldReturn {
  data: GetHelloResponse | null;
  isLoading: boolean;
  error: string | null;
  refetch: () => Promise<void>;
}

const apiClient = new JobSearchApiClient('');

export function useHelloWorld(): UseHelloWorldReturn {
  const [data, setData] = useState<GetHelloResponse | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const fetchData = useCallback(async () => {
    setIsLoading(true);
    setError(null);

    try {
      const response = await apiClient.getHello();
      setData(response);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'An error occurred');
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchData();
  }, [fetchData]);

  return { data, isLoading, error, refetch: fetchData };
}
