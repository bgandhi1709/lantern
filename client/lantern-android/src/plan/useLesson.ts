import { useMemo, useState } from 'react';

import { forwardAction } from './lessonActions';
import { lessonPages } from './lessonPages';
import { useConceptMedia } from './useConceptMedia';
import { useConceptProgress } from './useConceptProgress';
import { usePlanRequest } from './usePlanRequest';

type Place = { conceptId: string; page: number };

export function useLesson(childId: string, chapterId: string, firstConceptId: string) {
  const { plan, status, retry } = usePlanRequest(childId, chapterId);
  const [place, setPlace] = useState<Place>({ conceptId: firstConceptId, page: 0 });
  const toConcept = (conceptId: string) => setPlace({ conceptId, page: 0 });
  const progress = useConceptProgress(childId, chapterId, place.conceptId, toConcept);

  const concepts = plan?.concepts ?? [];
  const index = concepts.findIndex((concept) => concept.conceptId === place.conceptId);
  const concept = index >= 0 ? concepts[index] : null;
  const nextConcept = index >= 0 ? (concepts[index + 1] ?? null) : null;
  const pages = useMemo(() => (concept ? lessonPages(concept) : []), [concept]);
  const media = useConceptMedia(childId, chapterId, concept);

  const forward = forwardAction({
    lastPage: place.page === pages.length - 1,
    hasNextConcept: nextConcept !== null,
    started: progress.started,
  });

  return {
    status,
    retry,
    concept,
    conceptNumber: index + 1,
    conceptTotal: concepts.length,
    pages,
    page: place.page,
    media,
    forward,
    progress,
    back: () => setPlace((current) => ({ ...current, page: Math.max(0, current.page - 1) })),
    next: () =>
      setPlace((current) => ({ ...current, page: Math.min(pages.length - 1, current.page + 1) })),
    openNextConcept: () => {
      if (nextConcept) setPlace({ conceptId: nextConcept.conceptId, page: 0 });
    },
    start: () => {
      if (plan) progress.start(plan.planId);
    },
  };
}
