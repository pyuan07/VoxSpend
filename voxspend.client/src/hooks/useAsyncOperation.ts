import { useState, useCallback, useRef } from 'react';

interface UseAsyncOperationOptions {
  initialLoading?: boolean;
}

export function useAsyncOperation<T>(options: UseAsyncOperationOptions = {}) {
  const [data, setData] = useState<T | null>(null);
  const [loading, setLoading] = useState(options.initialLoading ?? false);
  const [error, setError] = useState<string | null>(null);
  // Only the latest call may update state, so a slow earlier response (e.g. after quickly
  // stepping through months) can't overwrite a newer one.
  const latestCall = useRef(0);

  const execute = useCallback(async (asyncFn: () => Promise<T>) => {
    const call = ++latestCall.current;
    try {
      setLoading(true);
      setError(null);
      const result = await asyncFn();
      if (call === latestCall.current) setData(result);
      return result;
    } catch (err) {
      if (call === latestCall.current) {
        setError(err instanceof Error ? err.message : 'An error occurred');
      }
      throw err;
    } finally {
      if (call === latestCall.current) setLoading(false);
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