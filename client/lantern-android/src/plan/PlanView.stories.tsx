import type { Meta, StoryObj } from '@storybook/react-native';
import { fn } from 'storybook/test';

import { LookProvider } from '../shared/theme';

import { LONG_PLAN, SHARING_PLAN, planProgress } from '../test/planFixtures';
import { PlanView } from './PlanView';

const AARYA = { id: 'aarya', name: 'Aarya', classLevel: 6 };

const meta = {
  title: 'Plan/PlanView',
  component: PlanView,
  args: {
    status: 'ready',
    plan: SHARING_PLAN,
    progress: planProgress(false),
    activeChild: AARYA,
    switcherChildren: [AARYA, { id: 'rohan', name: 'Rohan', classLevel: 3 }],
    sheetOpen: false,
    switchFailed: false,
    startStatus: 'not-started',
    onStart: fn(),
    onContinue: fn(),
    onBack: fn(),
    onOpenConcept: fn(),
    onOpenSheet: fn(),
    onCloseSheet: fn(),
    onPickChild: fn(),
    onTryAgain: fn(),
  },
} satisfies Meta<typeof PlanView>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Ready: Story = {};
export const Started: Story = { args: { startStatus: 'started', progress: planProgress(true) } };
export const ConceptOneChecked: Story = {
  args: { startStatus: 'started', progress: planProgress(true, 1) },
};
export const EveryConceptChecked: Story = {
  args: { startStatus: 'started', progress: planProgress(true, 3) },
};
export const ProgressUnknown: Story = { args: { progress: null } };
export const Loading: Story = { args: { status: 'loading', plan: null } };
export const Failed: Story = { args: { status: 'failed', plan: null } };
export const NoPlan: Story = { args: { status: 'no-plan', plan: null } };
export const SwitcherOpen: Story = { args: { sheetOpen: true } };
export const LongLabels: Story = { args: { plan: LONG_PLAN } };
export const SwitchFailed: Story = { args: { switchFailed: true } };
export const Dark: Story = {
  decorators: [
    (Story) => (
      <LookProvider appearance={{ theme: 'dark', textSize: 'default', colourScheme: 'teal' }}>
        <Story />
      </LookProvider>
    ),
  ],
};
export const LargestText: Story = {
  decorators: [
    (Story) => (
      <LookProvider appearance={{ theme: 'light', textSize: 'largest', colourScheme: 'teal' }}>
        <Story />
      </LookProvider>
    ),
  ],
};
