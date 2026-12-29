export type ForwardAction = 'next' | 'next-concept' | 'back-to-plan' | 'start';

export type PlanStarted = 'unknown' | 'not-started' | 'started';

type Place = { lastPage: boolean; hasNextConcept: boolean; started: PlanStarted };

export function forwardAction({ lastPage, hasNextConcept, started }: Place): ForwardAction {
  if (!lastPage) return 'next';
  if (started === 'not-started') return 'start';
  return hasNextConcept ? 'next-concept' : 'back-to-plan';
}
