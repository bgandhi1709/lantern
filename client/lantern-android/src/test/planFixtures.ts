import type { ChapterPlan, PlanConcept, PlanProgress } from '../plan/planApi';

const concept = (number: number, name: string, hasVideo: boolean): PlanConcept => ({
  conceptId: `zzbk101-c${number}`,
  number,
  name,
  summary: `What ${name.toLowerCase()} means, in one line.`,
  explain: `Say it simply: ${name.toLowerCase()} with things on the table.`,
  howTheBookShowsIt: 'A picture of plates and spoons in rows.',
  doItTogether: 'Share a handful of buttons between two cups.',
  watchOut: 'Do not count the same button twice.',
  parentNote: 'Keep it short and let your child do the sharing.',
  quickCheck: 'Ask how many each cup has now.',
  recall: [
    {
      question: 'How many does each cup get?',
      answer: 'Three each.',
      tryAtHome: 'Share nine spoons.',
    },
    { question: 'What is left over?', answer: 'Nothing is left.', tryAtHome: null },
  ],
  hasVideo,
});

export const SHARING_PLAN: ChapterPlan = {
  planId: 'plan:zzbk101',
  chapterId: 'zzbk101',
  number: 4,
  title: 'Sharing Fairly',
  summary: 'Making equal groups and noticing what is left over.',
  subjectId: 'mathematics',
  subjectName: 'Mathematics',
  classLevel: 6,
  concepts: [
    concept(1, 'Equal shares', true),
    concept(2, 'Leftovers', false),
    concept(3, 'Sharing in rows', true),
  ],
};

export const LONG_PLAN: ChapterPlan = {
  ...SHARING_PLAN,
  title: 'ભાગ પાડવા અને બાકી રહેતી વસ્તુઓને ઓળખવી: એક લાંબું શીર્ષક',
  concepts: [concept(1, 'समान हिस्से और बचे हुए सामान को पहचानना, एक लंबा नाम', true)],
};

export const LONG_CONCEPT = concept(
  2,
  'समान हिस्से और बचे हुए सामान को पहचानना, एक लंबा नाम',
  false,
);

export const planProgress = (started: boolean, checked = 0): PlanProgress => {
  const concepts = SHARING_PLAN.concepts.map((planned, index) => ({
    conceptId: planned.conceptId,
    checked: index < checked,
  }));
  return {
    started,
    currentConceptId: concepts.find((stage) => !stage.checked)?.conceptId ?? null,
    concepts,
    chapter: { conceptsChecked: checked },
  };
};
