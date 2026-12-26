import type { Meta, StoryObj } from '@storybook/react-native';

import { StartPlanCard } from './StartPlanCard';

const meta = {
  title: 'Plan/StartPlanCard',
  component: StartPlanCard,
  args: { failed: false },
} satisfies Meta<typeof StartPlanCard>;

export default meta;

type Story = StoryObj<typeof meta>;

export const BeforeStart: Story = {};
export const StartFailed: Story = { args: { failed: true } };
