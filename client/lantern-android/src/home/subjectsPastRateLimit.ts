import { ApiError } from '../shared/api';
import { fetchSubjects } from './homeApi';

export const RATE_LIMITED_POLL_MS = 15_000;
export const MAX_RATE_LIMITED_POLLS = 8;

const TOO_MANY_REQUESTS = 429;

const isRateLimited = (error: unknown) =>
  error instanceof ApiError && error.status === TOO_MANY_REQUESTS;

const wait = (ms: number) => new Promise<void>((resolve) => setTimeout(resolve, ms));

export async function subjectsPastRateLimit(childId: string, isCancelled: () => boolean) {
  let rateLimited = 0;
  for (;;) {
    try {
      return await fetchSubjects(childId);
    } catch (error) {
      if (isCancelled() || !isRateLimited(error) || rateLimited++ >= MAX_RATE_LIMITED_POLLS) {
        throw error;
      }
      await wait(RATE_LIMITED_POLL_MS);
      if (isCancelled()) return [];
    }
  }
}
