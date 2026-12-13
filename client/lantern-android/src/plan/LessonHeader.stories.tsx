import type { Meta, StoryObj } from '@storybook/react-native';
import { fn } from 'storybook/test';

import { LessonHeader } from './LessonHeader';

const meta = {
  title: 'Plan/LessonHeader',
  component: LessonHeader,
  args: {
    name: 'Equal shares',
    conceptNumber: 1,
    conceptTotal: 3,
    page: 1,
    pageTotal: 6,
    onClose: fn(),
  },
} satisfies Meta<typeof LessonHeader>;

export default meta;

type Story = StoryObj<typeof meta>;

export const SecondPage: Story = {};
export const LastPage: Story = { args: { page: 5 } };
export const LongName: Story = {
  args: {
    name: 'समान हिस्से और बचे हुए सामान को पहचानना, एक लंबा नाम जो दो पंक्तियों में जाता है',
  },
};
