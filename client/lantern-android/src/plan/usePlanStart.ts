import { useRef } from 'react';

import { markProgressChanged } from '../shared/progress';
import { useSubmit } from '../shared/submit';
import { startPlan } from './planApi';
import type { PlanProgress } from './planApi';

export function usePlanStart(
  childId: string,
  chapterId: string,
  onStarted: (progress: PlanProgress) => void,
) {
  const started = useRef<PlanProgress | null>(null);
  const { submit, submitting, failure, isBusy } = useSubmit(
    async (planId: string) => {
      started.current = await startPlan(childId, chapterId, planId);
      markProgressChanged();
    },
    () => {
      if (started.current) onStarted(started.current);
    },
    'stays',
  );

  return { start: submit, starting: submitting, startFailed: failure !== null, isStarting: isBusy };
}
