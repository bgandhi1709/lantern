import { useEffect, useState } from 'react';

import { ApiError } from '../shared/api';
import type { ChapterPlan } from './planApi';
import { keptPlan, loadPlan } from './planKeeper';

export type PlanStatus = 'loading' | 'ready' | 'failed' | 'no-plan';

type PlanResult = { request: string; status: PlanStatus; plan: ChapterPlan | null };

export function usePlanRequest(childId: string, chapterId: string) {
  const [attempt, setAttempt] = useState(0);
  const request = `${childId}/${chapterId}/${attempt}`;
  const [result, setResult] = useState<PlanResult | null>(() => {
    const plan = keptPlan(childId, chapterId);
    return plan ? { request, status: 'ready', plan } : null;
  });

  useEffect(() => {
    let cancelled = false;
    loadPlan(childId, chapterId)
      .then((plan) => {
        if (!cancelled) setResult({ request, status: 'ready', plan });
      })
      .catch((error: unknown) => {
        if (cancelled) return;
        const missing = error instanceof ApiError && error.code === 'plan-not-found';
        setResult({ request, status: missing ? 'no-plan' : 'failed', plan: null });
      });
    return () => {
      cancelled = true;
    };
  }, [childId, chapterId, request]);

  const current = result?.request === request ? result : null;
  const status: PlanStatus = current?.status ?? 'loading';

  return { plan: current?.plan ?? null, status, retry: () => setAttempt((n) => n + 1) };
}
