import type { Meta, StoryObj } from '@storybook/react-native';

import { PlanSection } from './PlanSection';

const meta = {
  title: 'Plan/PlanSection',
  component: PlanSection,
  args: { label: 'Do it together', text: 'Share a handful of buttons between two cups.' },
} satisfies Meta<typeof PlanSection>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {};
export const LongText: Story = {
  args: {
    text: 'बटन की एक मुट्ठी को दो कपों में बाँटिए और गिनिए कि हर कप में कितने बटन आए और कितने बचे, फिर उल्टा करके देखिए।',
  },
};
