import { useEffect, useState } from 'react';

import { useSubmit } from '../shared/submit';
import { fetchPlanProgress, startPlan } from './planApi';

export type StartStatus = 'unknown' | 'not-started' | 'starting' | 'failed' | 'started';

export function usePlanStart(childId: string, chapterId: string, onStarted: () => void) {
  const [started, setStarted] = useState<boolean | null>(null);

  useEffect(() => {
    const request = new AbortController();
    fetchPlanProgress(childId, chapterId, request.signal)
      .then((progress) => {
        if (!request.signal.aborted) setStarted(progress.started);
      })
      .catch(() => {
        if (!request.signal.aborted) setStarted(false);
      });
    return () => request.abort();
  }, [childId, chapterId]);

  const { submitting, failure, submit, isBusy } = useSubmit(
    (planId: string) => startPlan(childId, chapterId, planId),
    () => {
      setStarted(true);
      onStarted();
    },
  );

  const status = (): StartStatus => {
    if (started === null) return 'unknown';
    if (started) return 'started';
    if (submitting) return 'starting';
    return failure ? 'failed' : 'not-started';
  };

  return { startStatus: status(), start: submit, isStarting: isBusy };
}
