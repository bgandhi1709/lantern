import type { z } from 'zod';

import { createFamilyKeys, lockText, makeFamilyId } from '../shared/crypto';
import { keepFamilyKey } from '../shared/storage';
import { FAKE_UID, fakeRestoredSession } from './fakeFirebaseAuth';
import { SHARING_PLAN, planProgress } from './planFixtures';

export const AARYA = '11111111-1111-4111-8111-111111111111';
export const ROHAN = '22222222-2222-4222-8222-222222222222';
export const MIRA = '33333333-3333-4333-8333-333333333333';

export const AARYA_SUBJECTS = {
  items: [
    { subjectId: 'science', name: 'Science', icon: 'science', chapterCount: 12 },
    { subjectId: 'mathematics', name: 'Mathematics', icon: 'maths', chapterCount: 14 },
  ],
  nextCursor: null,
};

export const ROHAN_SUBJECTS = {
  items: [{ subjectId: 'english', name: 'English', icon: 'english', chapterCount: 4 }],
  nextCursor: null,
};

export const MIRA_SUBJECTS = {
  items: [{ subjectId: 'hindi', name: 'Hindi', icon: 'book', chapterCount: 9 }],
  nextCursor: null,
};

const SUBJECTS: Record<string, unknown> = {
  [AARYA]: AARYA_SUBJECTS,
  [ROHAN]: ROHAN_SUBJECTS,
  [MIRA]: MIRA_SUBJECTS,
};

export type FakeChapter = {
  chapterId: string;
  number: number;
  title: string;
  summary: string;
  state: 'not-started' | 'planned' | 'checked';
  action: 'plan' | 'continue' | 'open-plan';
  attemptCount: number;
  conceptsChecked: number;
  conceptCount: number | null;
};

type Started = [state: FakeChapter['state'], attempts: number, checked: number, of: number];

const CONCEPTS_IN_A_FAKE_CHAPTER = 5;

const chaptersOf = (subjectId: string, rows: [string, string, Started?][]): FakeChapter[] =>
  rows.map(([title, summary, started], index) => {
    const checked = started?.[2] ?? 0;
    const of = started?.[3] ?? CONCEPTS_IN_A_FAKE_CHAPTER;
    return {
      chapterId: `${subjectId}-${index + 1}`,
      number: index + 1,
      title,
      summary,
      state: started?.[0] ?? 'not-started',
      action: !started ? 'plan' : checked === of ? 'open-plan' : 'continue',
      attemptCount: started?.[1] ?? 0,
      conceptsChecked: checked,
      conceptCount: of,
    };
  });

export const CHAPTER_ROWS: Record<string, FakeChapter[]> = {
  [`${AARYA}/science`]: chaptersOf('science', [
    [
      'Materials Around Us',
      'The different materials around us and how we choose one for a job.',
      ['checked', 1, 5, 5],
    ],
    [
      'Changes of State',
      'How materials change between solid, liquid and gas.',
      ['planned', 1, 1, 4],
    ],
    ['Measurement of Length and Motion', 'How we measure length and tell whether something moves.'],
  ]),
  [`${AARYA}/mathematics`]: chaptersOf('mathematics', [
    [
      'Patterns in Mathematics',
      'Finding and continuing patterns in numbers and shapes.',
      ['checked', 1, 5, 5],
    ],
    [
      'Lines and Angles',
      'Straight lines, how they meet, and the angle between them.',
      ['planned', 1, 0, 5],
    ],
    [
      'Number Play',
      'Playing with numbers to see how they relate to one another.',
      ['planned', 2, 2, 5],
    ],
    ['Data Handling and Presentation', 'Collecting information and showing it in tables.'],
  ]),
  [`${ROHAN}/english`]: chaptersOf('english', [
    ['Poonam’s Day Out', 'A day spent noticing the animals, plants and people around us.'],
    ['The Plant Fairy', 'How a seed grows into a plant, told as a story.'],
  ]),
};

const PAGE_DEFAULT = 50;

export function chaptersPageOf(all: FakeChapter[], path: string) {
  const params = new URLSearchParams(path.split('?')[1] ?? '');
  const limit = Number(params.get('limit') ?? PAGE_DEFAULT);
  const offset = Number(params.get('cursor') ?? 0);
  const query = (params.get('q') ?? '').toLowerCase();
  const matching = all.filter((chapter) => chapter.title.toLowerCase().includes(query));
  const sum = (of: (chapter: FakeChapter) => number) =>
    all.reduce((total, chapter) => total + of(chapter), 0);
  return {
    items: matching.slice(offset, offset + limit),
    nextCursor: offset + limit < matching.length ? String(offset + limit) : null,
    progress: {
      conceptsChecked: sum((chapter) => chapter.conceptsChecked),
      conceptCount: sum((chapter) => chapter.conceptCount ?? 0),
      chaptersComplete: all.filter((chapter) => chapter.action === 'open-plan').length,
      chapterCount: all.length,
    },
  };
}

type FakeCheck = {
  checkId: string;
  checkNumber: number;
  takenAt: string;
  right: number;
  of: number;
  wrong: { conceptId: string; title: string }[];
};
type FakeAttempt = {
  attemptNumber: number;
  plannedAt: string;
  state: FakeChapter['state'];
  conceptsChecked: number;
  conceptCount: number;
  checks: FakeCheck[];
};

export const NUMBER_PLAY_ATTEMPTS: FakeAttempt[] = [
  {
    attemptNumber: 2,
    plannedAt: '2026-10-20T10:42:11+00:00',
    state: 'planned',
    conceptsChecked: 2,
    conceptCount: 5,
    checks: [],
  },
  {
    attemptNumber: 1,
    plannedAt: '2026-10-01T09:05:40+00:00',
    state: 'checked',
    conceptsChecked: 5,
    conceptCount: 5,
    checks: [
      {
        checkId: '7d0e0001-0000-4000-8000-000000000001',
        checkNumber: 1,
        takenAt: '2026-10-04T11:20:03+00:00',
        right: 2,
        of: 5,
        wrong: [
          { conceptId: 'c2', title: 'Place value' },
          { conceptId: 'c4', title: 'Expanded form' },
          { conceptId: 'c5', title: 'Odd and even' },
        ],
      },
    ],
  },
];

const HISTORIES: Record<string, FakeAttempt[]> = { 'mathematics-3': NUMBER_PLAY_ATTEMPTS };

export function historyPageOf(chapterId: string, path: string) {
  const all = HISTORIES[chapterId] ?? [];
  const params = new URLSearchParams(path.split('?')[1] ?? '');
  const limit = Number(params.get('limit') ?? PAGE_DEFAULT);
  const offset = Number(params.get('cursor') ?? 0);
  const [, rows] =
    Object.entries(CHAPTER_ROWS).find(([, chapters]) =>
      chapters.some((chapter) => chapter.chapterId === chapterId),
    ) ?? [];
  const row = rows?.find((chapter) => chapter.chapterId === chapterId);
  return {
    chapter: {
      chapterId,
      number: row?.number ?? 1,
      title: row?.title ?? 'Unknown',
      subjectId: chapterId.split('-')[0],
      subjectName: chapterId.startsWith('mathematics') ? 'Mathematics' : 'Science',
      state: row?.state ?? 'not-started',
      action: row?.action ?? 'plan',
      attemptCount: all.length,
      checkCount: all.reduce((sum, attempt) => sum + attempt.checks.length, 0),
      conceptsChecked: row?.conceptsChecked ?? 0,
      conceptCount: row?.conceptCount ?? null,
    },
    items: all.slice(offset, offset + limit),
    nextCursor: offset + limit < all.length ? String(offset + limit) : null,
  };
}

export async function registerFamilyOnThisPhone() {
  const { familyKey } = await createFamilyKeys(makeFamilyId());
  fakeRestoredSession();
  await keepFamilyKey(FAKE_UID, familyKey);
  return familyKey;
}

export function answerLikeTheApi(get: jest.Mock, familyKey: string, miraAdded = false) {
  get.mockImplementation(async (path: string, schema: z.ZodType) => {
    if (path === '/v1/me') {
      return schema.parse({
        board: 'cbse',
        children: [
          { childId: AARYA, name: lockText(familyKey, 'Aarya'), classLevel: 6 },
          { childId: ROHAN, name: lockText(familyKey, 'Rohan'), classLevel: 3 },
          ...(miraAdded
            ? [{ childId: MIRA, name: lockText(familyKey, 'Mira'), classLevel: 2 }]
            : []),
        ],
      });
    }
    const [, , , childId, kind, name, tail] = path.split('?')[0].split('/');
    if (kind === 'subjects' && tail === 'chapters') {
      return schema.parse(chaptersPageOf(CHAPTER_ROWS[`${childId}/${name}`] ?? [], path));
    }
    if (kind === 'chapters' && path.split('?')[0].endsWith('/plan/progress'))
      return schema.parse({
        ...planProgress(false),
        attemptNumber: null,
        ...historyPageOf(name, path),
      });
    if (kind === 'chapters' && tail === 'plan')
      return schema.parse({ ...SHARING_PLAN, chapterId: name, planId: `plan:${name}` });
    return schema.parse(SUBJECTS[childId]);
  });
}
