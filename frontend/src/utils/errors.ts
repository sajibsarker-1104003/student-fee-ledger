import axios from 'axios';

export function getErrorMessage(err: unknown): string {
  if (axios.isAxiosError(err)) {
    if (!err.response) {
      return err.code === 'ECONNABORTED'
        ? 'The server took too long to respond. Please try again.'
        : 'Cannot reach the server. Check that the backend is running on port 8080.';
    }
    const data = err.response.data as { message?: string; title?: string } | undefined;
    return data?.message ?? data?.title ?? `Request failed (HTTP ${err.response.status}).`;
  }
  return err instanceof Error ? err.message : 'Something went wrong. Please try again.';
}
