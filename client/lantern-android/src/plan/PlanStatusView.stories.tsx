import type { Meta, StoryObj } from '@storybook/react-native';
import { fn } from 'storybook/test';

import { PlanStatusView } from './PlanStatusView';

const meta = {
  title: 'Plan/PlanStatusView',
  component: PlanStatusView,
  args: { status: 'loading', onTryAgain: fn() },
} satisfies Meta<typeof PlanStatusView>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Loading: Story = {};
export const Failed: Story = { args: { status: 'failed' } };
export const NoPlan: Story = { args: { status: 'no-plan' } };
