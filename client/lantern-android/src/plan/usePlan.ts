import { useCallback, useEffect, useState } from 'react';

import { fetchUnlockedFamily } from '../home';
import type { HomeChild } from '../home';
import { ApiError } from '../shared/api';
import { getParent } from '../shared/session';
import { readFamilyKey, writeValue } from '../shared/storage';
import { conceptMedia, fetchPlan } from './planApi';
import type { ChapterPlan, ConceptMedia } from './planApi';

export type PlanStatus = 'loading' | 'ready' | 'failed' | 'no-plan';

type PlanResult = { request: string; status: PlanStatus; plan: ChapterPlan | null };
type LoadedMedia = { conceptId: string; sources: ConceptMedia };

export function usePlan(childId: string, chapterId: string) {
  const [attempt, setAttempt] = useState(0);
  const request = `${childId}/${chapterId}/${attempt}`;
  const [result, setResult] = useState<PlanResult | null>(null);
  const [children, setChildren] = useState<HomeChild[]>([]);
  const [openConceptId, setOpenConceptId] = useState<string | null>(null);
  const [loadedMedia, setLoadedMedia] = useState<LoadedMedia | null>(null);

  useEffect(() => {
    let cancelled = false;
    fetchPlan(childId, chapterId)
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
  const plan = current?.plan ?? null;
  const status: PlanStatus = current?.status ?? 'loading';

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

  const openConcept = plan?.concepts.find((concept) => concept.conceptId === openConceptId);
  const wantsMedia = openConcept?.hasVideo === true;

  useEffect(() => {
    let cancelled = false;
    if (!wantsMedia || openConceptId === null) return;
    conceptMedia(childId, chapterId, openConceptId)
      .then((sources) => {
        if (!cancelled) setLoadedMedia({ conceptId: openConceptId, sources });
      })
      .catch(() => undefined);
    return () => {
      cancelled = true;
    };
  }, [childId, chapterId, openConceptId, wantsMedia]);

  const toggleConcept = useCallback(
    (conceptId: string) =>
      setOpenConceptId((current) => (current === conceptId ? null : conceptId)),
    [],
  );

  const switchChild = useCallback(
    (id: string) => writeValue('activeChildId', id).catch(() => undefined),
    [],
  );

  return {
    plan,
    status,
    children,
    activeChild: children.find((child) => child.id === childId) ?? null,
    openConceptId,
    media: wantsMedia && loadedMedia?.conceptId === openConceptId ? loadedMedia.sources : null,
    toggleConcept,
    switchChild,
    retry: () => setAttempt((n) => n + 1),
  };
}
