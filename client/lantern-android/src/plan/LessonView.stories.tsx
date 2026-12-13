import type { Meta, StoryObj } from '@storybook/react-native';
import { fn } from 'storybook/test';

import { LookProvider } from '../shared/theme';

import { lessonPages } from './lessonPages';
import { LessonView } from './LessonView';
import { LONG_PLAN, SHARING_PLAN } from '../test/planFixtures';

const concept = SHARING_PLAN.concepts[0];

const meta = {
  title: 'Plan/LessonView',
  component: LessonView,
  args: {
    status: 'ready',
    concept,
    conceptNumber: 1,
    conceptTotal: 3,
    pages: lessonPages(concept),
    page: 0,
    media: {
      poster: { uri: 'https://example.test/poster.webp', headers: {} },
      video: { uri: 'https://example.test/video.mp4', headers: {} },
    },
    hasNextConcept: true,
    onClose: fn(),
    onBack: fn(),
    onNext: fn(),
    onNextConcept: fn(),
    onTryAgain: fn(),
  },
} satisfies Meta<typeof LessonView>;

export default meta;

type Story = StoryObj<typeof meta>;

export const BeforeYouStart: Story = {};
export const VideoNotLoadedYet: Story = { args: { media: null } };
export const Explain: Story = { args: { page: 1 } };
export const QuickCheck: Story = { args: { page: 4 } };
export const Recall: Story = { args: { page: 5 } };
export const LastConceptRecall: Story = {
  args: { page: 5, conceptNumber: 3, hasNextConcept: false },
};
export const Loading: Story = { args: { status: 'loading', concept: null, pages: [] } };
export const Failed: Story = { args: { status: 'failed', concept: null, pages: [] } };
export const LongLabels: Story = {
  args: { concept: LONG_PLAN.concepts[0], pages: lessonPages(LONG_PLAN.concepts[0]), page: 1 },
};
export const Dark: Story = {
  decorators: [
    (Story) => (
      <LookProvider appearance={{ theme: 'dark', textSize: 'default', colourScheme: 'teal' }}>
        <Story />
      </LookProvider>
    ),
  ],
};
export const LargestText: Story = {
  args: { page: 1 },
  decorators: [
    (Story) => (
      <LookProvider appearance={{ theme: 'light', textSize: 'largest', colourScheme: 'teal' }}>
        <Story />
      </LookProvider>
    ),
  ],
};
