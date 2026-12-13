import type { PlanConcept } from './planApi';

export type LessonStep = 'explain' | 'howTheBookShowsIt' | 'doItTogether' | 'quickCheck';

export type LessonPage =
  | { kind: 'intro' }
  | { kind: 'step'; step: LessonStep; number: number; text: string }
  | { kind: 'recall' };

const STEPS: LessonStep[] = ['explain', 'howTheBookShowsIt', 'doItTogether', 'quickCheck'];

export function lessonPages(concept: PlanConcept): LessonPage[] {
  return [
    { kind: 'intro' },
    ...STEPS.map((step, index) => ({
      kind: 'step' as const,
      step,
      number: index + 1,
      text: concept[step],
    })),
    { kind: 'recall' },
  ];
}
