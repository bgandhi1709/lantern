import type { Meta, StoryObj } from '@storybook/react-native';

import { ConceptBar } from './ConceptBar';

const meta = {
  title: 'Shared/ConceptBar',
  component: ConceptBar,
  args: { checked: 2, total: 6 },
} satisfies Meta<typeof ConceptBar>;

export default meta;

type Story = StoryObj<typeof meta>;

export const SomeChecked: Story = {};
export const NothingYet: Story = { args: { checked: 0 } };
export const EveryConceptChecked: Story = { args: { checked: 6 } };
export const AWholeSubject: Story = { args: { checked: 17, total: 128 } };
