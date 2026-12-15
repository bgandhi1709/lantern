import type { Meta, StoryObj } from '@storybook/react-native';
import { fn } from 'storybook/test';

import { StartFooter } from './StartFooter';

const meta = {
  title: 'Plan/StartFooter',
  component: StartFooter,
  args: { status: 'not-started', onStart: fn(), onContinue: fn() },
} satisfies Meta<typeof StartFooter>;

export default meta;

type Story = StoryObj<typeof meta>;

export const NotStarted: Story = {};
export const Starting: Story = { args: { status: 'starting' } };
export const Failed: Story = { args: { status: 'failed' } };
export const Started: Story = { args: { status: 'started' } };
