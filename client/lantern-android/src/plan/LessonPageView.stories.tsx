import type { Meta, StoryObj } from '@storybook/react-native';

import { SHARING_PLAN } from '../test/planFixtures';
import { LessonPageView } from './LessonPageView';

const concept = SHARING_PLAN.concepts[1];

const meta = {
  title: 'Plan/LessonPageView',
  component: LessonPageView,
  args: { concept, page: { kind: 'intro' }, media: null },
} satisfies Meta<typeof LessonPageView>;

export default meta;

type Story = StoryObj<typeof meta>;

export const IntroWithoutVideo: Story = {};
export const Step: Story = {
  args: { page: { kind: 'step', step: 'doItTogether', number: 3, text: concept.doItTogether } },
};
export const Recall: Story = { args: { page: { kind: 'recall' } } };
