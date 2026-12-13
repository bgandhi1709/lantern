import type { Meta, StoryObj } from '@storybook/react-native';

import { LONG_PLAN, SHARING_PLAN } from '../test/planFixtures';
import { PlanChapterCard } from './PlanChapterCard';

const meta = {
  title: 'Plan/PlanChapterCard',
  component: PlanChapterCard,
  args: { plan: SHARING_PLAN },
} satisfies Meta<typeof PlanChapterCard>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {};
export const OneConcept: Story = {
  args: { plan: { ...SHARING_PLAN, concepts: SHARING_PLAN.concepts.slice(0, 1) } },
};
export const LongTitle: Story = { args: { plan: LONG_PLAN } };
