import { z } from 'zod';

import { api } from '../shared/api';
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

const ProgressResponse = z.object({ started: z.boolean() });

export type ChapterPlan = z.infer<typeof PlanResponse>;
export type PlanConcept = z.infer<typeof ConceptResponse>;
export type ConceptMedia = { poster: MediaSource; video: MediaSource };

const chapterPath = (childId: string, chapterId: string) =>
  `/v1/children/${childId}/chapters/${encodeURIComponent(chapterId)}`;

export function fetchPlan(childId: string, chapterId: string) {
  return api.get(`${chapterPath(childId, chapterId)}/plan`, PlanResponse);
}

const progressPath = (childId: string, chapterId: string) =>
  `/v1/children/${childId}/progress/plan/${encodeURIComponent(chapterId)}`;

export function fetchPlanProgress(childId: string, chapterId: string) {
  return api.get(progressPath(childId, chapterId), ProgressResponse);
}

export function startPlan(childId: string, chapterId: string, planId: string) {
  return api.post(progressPath(childId, chapterId), ProgressResponse, { contentId: planId });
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
