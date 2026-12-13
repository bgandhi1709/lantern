import type { Meta, StoryObj } from '@storybook/react-native';
import { fn } from 'storybook/test';

import { LessonFooter } from './LessonFooter';

const meta = {
  title: 'Plan/LessonFooter',
  component: LessonFooter,
  args: {
    firstPage: false,
    lastPage: false,
    hasNextConcept: true,
    onBack: fn(),
    onNext: fn(),
    onNextConcept: fn(),
    onClose: fn(),
  },
} satisfies Meta<typeof LessonFooter>;

export default meta;

type Story = StoryObj<typeof meta>;

export const MiddlePage: Story = {};
export const FirstPage: Story = { args: { firstPage: true } };
export const LastPageNextConcept: Story = { args: { lastPage: true } };
export const LastPageLastConcept: Story = { args: { lastPage: true, hasNextConcept: false } };
