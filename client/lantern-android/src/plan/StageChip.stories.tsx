import type { Meta, StoryObj } from '@storybook/react-native';

import { StageChip } from './StageChip';

const meta = {
  title: 'Plan/StageChip',
  component: StageChip,
  args: { label: '✓ Checked', on: true },
} satisfies Meta<typeof StageChip>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Reached: Story = {};
export const NotYet: Story = { args: { label: 'Not checked yet', on: false } };
