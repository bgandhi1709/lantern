import type { Meta, StoryObj } from '@storybook/react-native';
import { fn } from 'storybook/test';

import { LessonFooter } from './LessonFooter';

const meta = {
  title: 'Plan/LessonFooter',
  component: LessonFooter,
  args: {
    firstPage: false,
    forward: 'next',
    starting: false,
    onBack: fn(),
    onNext: fn(),
    onNextConcept: fn(),
    onStart: fn(),
    onClose: fn(),
  },
} satisfies Meta<typeof LessonFooter>;

export default meta;

type Story = StoryObj<typeof meta>;

export const MiddlePage: Story = {};
export const FirstPage: Story = { args: { firstPage: true } };
export const LastPageBeforeStart: Story = { args: { forward: 'start' } };
export const LastPageStarting: Story = { args: { forward: 'start', starting: true } };
export const LastPageNextConcept: Story = { args: { forward: 'next-concept' } };
export const LastPageLastConcept: Story = { args: { forward: 'back-to-plan' } };
