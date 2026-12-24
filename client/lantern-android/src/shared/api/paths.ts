export const chapterPath = (childId: string, chapterId: string) =>
  `/v1/children/${childId}/chapters/${encodeURIComponent(chapterId)}`;

export const planProgressPath = (childId: string, chapterId: string) =>
  `${chapterPath(childId, chapterId)}/plan/progress`;

export const conceptProgressPath = (childId: string, chapterId: string, conceptId: string) =>
  `${planProgressPath(childId, chapterId)}/concepts/${encodeURIComponent(conceptId)}`;
