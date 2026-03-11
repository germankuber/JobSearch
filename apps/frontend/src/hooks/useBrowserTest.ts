import { useState, useCallback } from 'react';
import { JobSearchApiClient, TestBrowserCommand, TestBrowserResponse } from '@/services/api/JobSearchApiClient';

interface UseBrowserTestReturn {
  data: TestBrowserResponse | null;
  isLoading: boolean;
  error: string | null;
  runTest: (searchTerm: string) => Promise<void>;
  reset: () => void;
}

const apiClient = new JobSearchApiClient('');

export function useBrowserTest(): UseBrowserTestReturn {
  const [data, setData] = useState<TestBrowserResponse | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const runTest = useCallback(async (searchTerm: string) => {
    setIsLoading(true);
    setError(null);
    setData(null);

    try {
      const command = new TestBrowserCommand({ searchTerm });
      const response = await apiClient.testBrowser(command);
      setData(response);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'An error occurred');
    } finally {
      setIsLoading(false);
    }
  }, []);

  const reset = useCallback(() => {
    setData(null);
    setError(null);
  }, []);

  return { data, isLoading, error, runTest, reset };
}
