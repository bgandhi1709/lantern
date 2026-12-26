import type { Meta, StoryObj } from '@storybook/react-native';

import { LONG_PLAN, SHARING_PLAN, planProgress } from '../test/planFixtures';
import { PlanChapterCard } from './PlanChapterCard';

const meta = {
  title: 'Plan/PlanChapterCard',
  component: PlanChapterCard,
  args: { plan: SHARING_PLAN, progress: planProgress(true, 1) },
} satisfies Meta<typeof PlanChapterCard>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {};
export const NotStarted: Story = { args: { progress: planProgress(false) } };
export const ProgressUnknown: Story = { args: { progress: null } };
export const OneConcept: Story = {
  args: { plan: { ...SHARING_PLAN, concepts: SHARING_PLAN.concepts.slice(0, 1) }, progress: null },
};
export const LongTitle: Story = { args: { plan: LONG_PLAN } };
