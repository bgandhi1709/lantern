import type { Meta, StoryObj } from '@storybook/react-native';
import { fn } from 'storybook/test';

import { LONG_PLAN, SHARING_PLAN } from '../test/planFixtures';
import { ConceptRow } from './ConceptRow';

const stage = (checked: boolean) => ({
  conceptId: SHARING_PLAN.concepts[1]?.conceptId ?? '',
  checked,
});

const meta = {
  title: 'Plan/ConceptRow',
  component: ConceptRow,
  args: {
    concept: SHARING_PLAN.concepts[1],
    stage: stage(false),
    current: false,
    onOpen: fn(),
  },
} satisfies Meta<typeof ConceptRow>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Current: Story = { args: { current: true } };
export const NotChecked: Story = {};
export const Checked: Story = { args: { stage: stage(true) } };
export const ProgressUnknown: Story = { args: { stage: null } };
export const LongName: Story = { args: { concept: LONG_PLAN.concepts[0], current: true } };
