import { fetchPlan } from './planApi';
import type { ChapterPlan } from './planApi';

const KEPT_PLANS = 5;

type Kept = { loading: Promise<ChapterPlan>; plan: ChapterPlan | null };

const kept = new Map<string, Kept>();

const keyOf = (childId: string, chapterId: string) => `${childId}/${chapterId}`;

function used(key: string) {
  const entry = kept.get(key);
  if (!entry) return null;
  kept.delete(key);
  kept.set(key, entry);
  return entry;
}

function dropLeastRecentlyUsed() {
  while (kept.size > KEPT_PLANS) {
    const oldest = kept.keys().next().value;
    if (oldest === undefined) return;
    kept.delete(oldest);
  }
}

export function keptPlan(childId: string, chapterId: string) {
  return used(keyOf(childId, chapterId))?.plan ?? null;
}

export function loadPlan(childId: string, chapterId: string) {
  const key = keyOf(childId, chapterId);
  const existing = used(key);
  if (existing) return existing.loading;

  const entry: Kept = { loading: fetchPlan(childId, chapterId), plan: null };
  entry.loading.then(
    (plan) => {
      entry.plan = plan;
    },
    () => kept.delete(key),
  );
  kept.set(key, entry);
  dropLeastRecentlyUsed();
  return entry.loading;
}

export function forgetPlans() {
  kept.clear();
}
