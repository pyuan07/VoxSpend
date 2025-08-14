import { useState, useCallback } from 'react';

interface UseAsyncOperationOptions {
  initialLoading?: boolean;
}

export function useAsyncOperation<T>(options: UseAsyncOperationOptions = {}) {
  const [data, setData] = useState<T | null>(null);
  const [loading, setLoading] = useState(options.initialLoading ?? false);
  const [error, setError] = useState<string | null>(null);

  const execute = useCallback(async (asyncFn: () => Promise<T>) => {
    try {
      setLoading(true);
      setError(null);
      const result = await asyncFn();
      setData(result);
      return result;
    } catch (err) {
      const errorMessage = err instanceof Error ? err.message : 'An error occurred';
      setError(errorMessage);
      throw err;
    } finally {
      setLoading(false);
    }
  }, []);

  const reset = useCallback(() => {
    setData(null);
    setError(null);
    setLoading(false);
  }, []);

  const retry = useCallback(async (asyncFn: () => Promise<T>) => {
    setError(null);
    return execute(asyncFn);
  }, [execute]);

  return {
    data,
    loading,
    error,
    execute,
    reset,
    retry,
    setData,
    setError,
    setLoading,
  };
}