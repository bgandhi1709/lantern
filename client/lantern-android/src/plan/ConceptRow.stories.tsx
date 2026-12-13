import type { Meta, StoryObj } from '@storybook/react-native';
import { fn } from 'storybook/test';

import { LONG_PLAN, SHARING_PLAN } from '../test/planFixtures';
import { ConceptRow } from './ConceptRow';

const meta = {
  title: 'Plan/ConceptRow',
  component: ConceptRow,
  args: { concept: SHARING_PLAN.concepts[1], open: false, media: null, onToggle: fn() },
} satisfies Meta<typeof ConceptRow>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Closed: Story = {};
export const Open: Story = { args: { open: true } };
export const LongName: Story = { args: { concept: LONG_PLAN.concepts[0] } };
