import { z } from 'zod';

import { api } from '../shared/api';
import { chapterPath, conceptProgressPath, planProgressPath } from '../shared/api/paths';
import type { MediaSource } from '../shared/api';

const RecallQuestion = z.object({
  question: z.string(),
  answer: z.string(),
  tryAtHome: z.string().nullable(),
});

const ConceptResponse = z.object({
  conceptId: z.string(),
  number: z.number().int(),
  name: z.string(),
  summary: z.string(),
  explain: z.string(),
  howTheBookShowsIt: z.string(),
  doItTogether: z.string(),
  watchOut: z.string(),
  parentNote: z.string(),
  quickCheck: z.string(),
  recall: z.array(RecallQuestion),
  hasVideo: z.boolean(),
});

const PlanResponse = z.object({
  planId: z.string(),
  chapterId: z.string(),
  number: z.number().int(),
  title: z.string(),
  summary: z.string(),
  subjectId: z.string(),
  subjectName: z.string(),
  classLevel: z.number().int(),
  concepts: z.array(ConceptResponse),
});

const ConceptStageResponse = z.object({
  conceptId: z.string(),
  checked: z.boolean(),
});

const ProgressResponse = z.object({
  started: z.boolean(),
  currentConceptId: z.string().nullable(),
  concepts: z.array(ConceptStageResponse),
  chapter: z.object({
    conceptsChecked: z.number().int(),
  }),
});

export type ChapterPlan = z.infer<typeof PlanResponse>;
export type PlanConcept = z.infer<typeof ConceptResponse>;
export type ConceptMedia = { poster: MediaSource; video: MediaSource };
export type PlanProgress = z.infer<typeof ProgressResponse>;
export type ConceptStage = z.infer<typeof ConceptStageResponse>;

export function fetchPlan(childId: string, chapterId: string) {
  return api.get(`${chapterPath(childId, chapterId)}/plan`, PlanResponse);
}

export function fetchPlanProgress(childId: string, chapterId: string, cancel?: AbortSignal) {
  return api.get(`${planProgressPath(childId, chapterId)}?limit=1`, ProgressResponse, cancel);
}

export function startPlan(childId: string, chapterId: string, planId: string) {
  return api.post(planProgressPath(childId, chapterId), ProgressResponse, { planId });
}

export function markConceptOpened(
  childId: string,
  chapterId: string,
  conceptId: string,
  cancel?: AbortSignal,
) {
  return api.post(
    `${conceptProgressPath(childId, chapterId, conceptId)}/opened`,
    ProgressResponse,
    undefined,
    cancel,
  );
}

export async function conceptMedia(
  childId: string,
  chapterId: string,
  conceptId: string,
): Promise<ConceptMedia> {
  const path = `${chapterPath(childId, chapterId)}/concepts/${encodeURIComponent(conceptId)}`;
  const [poster, video] = await Promise.all([
    api.source(`${path}/poster`),
    api.source(`${path}/video`),
  ]);
  return { poster, video };
}
