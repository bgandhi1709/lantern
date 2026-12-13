import { useEffect, useState } from 'react';

import { conceptMedia } from './planApi';
import type { ConceptMedia, PlanConcept } from './planApi';

type LoadedMedia = { conceptId: string; sources: ConceptMedia };

export function useConceptMedia(childId: string, chapterId: string, concept: PlanConcept | null) {
  const [loaded, setLoaded] = useState<LoadedMedia | null>(null);
  const conceptId = concept?.hasVideo ? concept.conceptId : null;

  useEffect(() => {
    let cancelled = false;
    if (conceptId === null) return;
    conceptMedia(childId, chapterId, conceptId)
      .then((sources) => {
        if (!cancelled) setLoaded({ conceptId, sources });
      })
      .catch(() => undefined);
    return () => {
      cancelled = true;
    };
  }, [childId, chapterId, conceptId]);

  return conceptId !== null && loaded?.conceptId === conceptId ? loaded.sources : null;
}
