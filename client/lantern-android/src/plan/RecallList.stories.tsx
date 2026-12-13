import type { Meta, StoryObj } from '@storybook/react-native';

import { SHARING_PLAN } from '../test/planFixtures';
import { RecallList } from './RecallList';

const meta = {
  title: 'Plan/RecallList',
  component: RecallList,
  args: { recall: SHARING_PLAN.concepts[0].recall },
} satisfies Meta<typeof RecallList>;

export default meta;

type Story = StoryObj<typeof meta>;

export const WithAndWithoutHomeActivity: Story = {};
export const OneQuestion: Story = { args: { recall: SHARING_PLAN.concepts[0].recall.slice(0, 1) } };
