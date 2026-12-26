import { z } from 'zod';

import { api } from '../shared/api';

export const CHAPTERS_PAGE_SIZE = 20;

export const CHAPTER_STATES = ['not-started', 'planned', 'checked'] as const;
export type ChapterState = (typeof CHAPTER_STATES)[number];

export const CHAPTER_ACTIONS = ['plan', 'continue', 'open-plan'] as const;

const ChaptersPage = z.object({
  items: z.array(
    z.object({
      chapterId: z.string(),
      number: z.number().int(),
      title: z.string(),
      summary: z.string(),
      state: z.enum(CHAPTER_STATES),
      action: z.enum(CHAPTER_ACTIONS),
      attemptCount: z.number().int(),
      conceptsChecked: z.number().int(),
      conceptCount: z.number().int().nullable(),
    }),
  ),
  nextCursor: z.string().nullable(),
  progress: z.object({
    conceptsChecked: z.number().int(),
    conceptCount: z.number().int(),
    chaptersComplete: z.number().int(),
    chapterCount: z.number().int(),
  }),
});

export type Chapter = z.infer<typeof ChaptersPage>['items'][number];
export type SubjectProgress = z.infer<typeof ChaptersPage>['progress'];

export async function fetchChaptersPage(
  childId: string,
  subjectId: string,
  query: string,
  cursor: string | null,
) {
  const params = [`limit=${CHAPTERS_PAGE_SIZE}`];
  if (query !== '') params.push(`q=${encodeURIComponent(query)}`);
  if (cursor !== null) params.push(`cursor=${encodeURIComponent(cursor)}`);
  const path = `/v1/children/${childId}/subjects/${encodeURIComponent(subjectId)}/chapters`;
  const page = await api.get(`${path}?${params.join('&')}`, ChaptersPage);
  return { items: page.items, nextCursor: page.nextCursor, meta: page.progress };
}
