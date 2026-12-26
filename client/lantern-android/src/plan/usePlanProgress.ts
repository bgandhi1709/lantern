import { useCallback, useEffect, useState } from 'react';

import { useReloadOnProgressChange } from '../shared/progress';
import { fetchPlanProgress } from './planApi';
import type { PlanProgress } from './planApi';
import { usePlanStart } from './usePlanStart';

export type StartStatus = 'unknown' | 'not-started' | 'starting' | 'failed' | 'started';

export function usePlanProgress(childId: string, chapterId: string, onStarted: () => void) {
  const [progress, setProgress] = useState<PlanProgress | null>(null);
  const [readFailed, setReadFailed] = useState(false);
  const [reads, setReads] = useState(0);
  const reread = useCallback(() => setReads((count) => count + 1), []);
  const seenChanges = useReloadOnProgressChange(true, reread);

  useEffect(() => {
    const request = new AbortController();
    fetchPlanProgress(childId, chapterId, request.signal)
      .then((read) => {
        if (request.signal.aborted) return;
        setProgress(read);
        setReadFailed(false);
      })
      .catch(() => {
        if (!request.signal.aborted) setReadFailed(true);
      });
    return () => request.abort();
  }, [childId, chapterId, reads]);

  const { start, starting, startFailed, isStarting } = usePlanStart(
    childId,
    chapterId,
    (started) => {
      setProgress(started);
      seenChanges();
      onStarted();
    },
  );

  const status = (): StartStatus => {
    if (progress?.started) return 'started';
    if (starting) return 'starting';
    if (startFailed) return 'failed';
    return progress || readFailed ? 'not-started' : 'unknown';
  };

  return { progress, startStatus: status(), start, isStarting };
}
