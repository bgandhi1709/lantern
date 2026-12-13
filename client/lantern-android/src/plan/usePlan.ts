import { useCallback, useEffect, useState } from 'react';

import { fetchUnlockedFamily } from '../home';
import type { HomeChild } from '../home';
import { getParent } from '../shared/session';
import { readFamilyKey, writeValue } from '../shared/storage';
import { useReduceMotion } from '../shared/ui/useReduceMotion';
import { conceptMedia } from './planApi';
import { prefetchVideos } from './prefetchVideos';
import { usePlanRequest } from './usePlanRequest';

export type { PlanStatus } from './usePlanRequest';

export function usePlan(childId: string, chapterId: string) {
  const { plan, status, retry } = usePlanRequest(childId, chapterId);
  const [children, setChildren] = useState<HomeChild[]>([]);
  const reduceMotion = useReduceMotion();
  const videoIds = (plan?.concepts ?? [])
    .filter((concept) => concept.hasVideo)
    .map((concept) => concept.conceptId)
    .join(',');

  useEffect(() => {
    if (reduceMotion || videoIds === '') return;
    let stopped = false;
    const sources = () =>
      Promise.all(
        videoIds
          .split(',')
          .map((conceptId) =>
            conceptMedia(childId, chapterId, conceptId).then((media) => media.video),
          ),
      );
    prefetchVideos(sources, () => stopped).catch(() => undefined);
    return () => {
      stopped = true;
    };
  }, [childId, chapterId, videoIds, reduceMotion]);

  useEffect(() => {
    let cancelled = false;
    readFamilyKey(getParent().uid)
      .then((familyKey) => (familyKey ? fetchUnlockedFamily(familyKey) : null))
      .then((family) => {
        if (!cancelled && family) setChildren(family.children);
      })
      .catch(() => undefined);
    return () => {
      cancelled = true;
    };
  }, []);

  const switchChild = useCallback(
    (id: string) => writeValue('activeChildId', id).catch(() => undefined),
    [],
  );

  return {
    plan,
    status,
    children,
    activeChild: children.find((child) => child.id === childId) ?? null,
    switchChild,
    retry,
  };
}
