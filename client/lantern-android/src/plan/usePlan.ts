import { useCallback, useEffect, useState } from 'react';

import { fetchSignedInFamily } from '../home';
import type { HomeChild } from '../home';
import { writeValue } from '../shared/storage';
import { useReduceMotion } from '../shared/ui/useReduceMotion';
import { conceptMedia } from './planApi';
import { prefetchVideos } from './prefetchVideos';
import { usePlanRequest } from './usePlanRequest';

export type { PlanStatus } from './usePlanRequest';

export function usePlan(childId: string, chapterId: string) {
  const { plan, status, retry } = usePlanRequest(childId, chapterId);
  const [children, setChildren] = useState<HomeChild[]>([]);
  const reduceMotion = useReduceMotion();

  useEffect(() => {
    if (reduceMotion || !plan) return;
    const videoIds = plan.concepts
      .filter((concept) => concept.hasVideo)
      .map((concept) => concept.conceptId);
    if (videoIds.length === 0) return;
    let stopped = false;
    const sources = () =>
      Promise.all(
        videoIds.map((conceptId) =>
          conceptMedia(childId, chapterId, conceptId).then((media) => media.video),
        ),
      );
    prefetchVideos(sources, () => stopped).catch(() => undefined);
    return () => {
      stopped = true;
    };
  }, [childId, chapterId, plan, reduceMotion]);

  useEffect(() => {
    let cancelled = false;
    fetchSignedInFamily()
      .then((family) => {
        if (!cancelled) setChildren(family.children);
      })
      .catch(() => undefined);
    return () => {
      cancelled = true;
    };
  }, []);

  const switchChild = useCallback((id: string) => writeValue('activeChildId', id), []);

  return {
    plan,
    status,
    children,
    activeChild: children.find((child) => child.id === childId) ?? null,
    switchChild,
    retry,
  };
}
