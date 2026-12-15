import { useEffect, useState } from 'react';

import { useSubmit } from '../shared/submit';
import { fetchPlanProgress, startPlan } from './planApi';

export type StartStatus = 'unknown' | 'not-started' | 'starting' | 'failed' | 'started';

export function usePlanStart(childId: string, chapterId: string, onStarted: () => void) {
  const [started, setStarted] = useState<boolean | null>(null);

  useEffect(() => {
    let cancelled = false;
    fetchPlanProgress(childId, chapterId)
      .then((progress) => {
        if (!cancelled) setStarted(progress.started);
      })
      .catch(() => {
        if (!cancelled) setStarted(false);
      });
    return () => {
      cancelled = true;
    };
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
