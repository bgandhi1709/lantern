import { useEffect, useRef, useState } from 'react';

import { ApiError } from '../shared/api';
import type { PlanStarted } from './lessonActions';
import { fetchPlanProgress, markConceptOpened } from './planApi';
import type { PlanProgress } from './planApi';
import { usePlanStart } from './usePlanStart';

const answeredByServer = (error: unknown) => error instanceof ApiError && error.status !== null;

function recordOpened(childId: string, chapterId: string, conceptId: string, cancel: AbortSignal) {
  return markConceptOpened(childId, chapterId, conceptId, cancel).catch((error: unknown) => {
    if (cancel.aborted || !answeredByServer(error)) throw error;
    return fetchPlanProgress(childId, chapterId, cancel);
  });
}

function startedOf(progress: PlanProgress | null): PlanStarted {
  if (progress === null) return 'unknown';
  return progress.started ? 'started' : 'not-started';
}

export function useConceptProgress(
  childId: string,
  chapterId: string,
  conceptId: string,
  onStarted: (firstConceptId: string) => void,
) {
  const [progress, setProgress] = useState<PlanProgress | null>(null);
  const openedByStart = useRef<string | null>(null);

  useEffect(() => {
    if (openedByStart.current === conceptId) {
      openedByStart.current = null;
      return;
    }
    const request = new AbortController();
    recordOpened(childId, chapterId, conceptId, request.signal)
      .then((read) => {
        if (!request.signal.aborted) setProgress(read);
      })
      .catch(() => undefined);
    return () => request.abort();
  }, [childId, chapterId, conceptId]);

  const { start, starting, startFailed, isStarting } = usePlanStart(
    childId,
    chapterId,
    (started) => {
      const first = started.concepts[0]?.conceptId ?? conceptId;
      openedByStart.current = first === conceptId ? null : first;
      setProgress(started);
      onStarted(first);
    },
  );

  return { started: startedOf(progress), start, starting, startFailed, isStarting };
}
