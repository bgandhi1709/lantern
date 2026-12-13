import type { Meta, StoryObj } from '@storybook/react-native';
import { fn } from 'storybook/test';

import { LONG_PLAN, SHARING_PLAN } from '../test/planFixtures';
import { PlanView } from './PlanView';

const AARYA = { id: 'aarya', name: 'Aarya', classLevel: 6 };

const meta = {
  title: 'Plan/PlanView',
  component: PlanView,
  args: {
    status: 'ready',
    plan: SHARING_PLAN,
    openConceptId: null,
    media: null,
    activeChild: AARYA,
    switcherChildren: [AARYA, { id: 'rohan', name: 'Rohan', classLevel: 3 }],
    sheetOpen: false,
    onBack: fn(),
    onToggleConcept: fn(),
    onOpenSheet: fn(),
    onCloseSheet: fn(),
    onPickChild: fn(),
    onTryAgain: fn(),
  },
} satisfies Meta<typeof PlanView>;

export default meta;

type Story = StoryObj<typeof meta>;

export const Ready: Story = {};
export const ConceptOpen: Story = { args: { openConceptId: 'zzbk101-c2' } };
export const ConceptOpenWithVideo: Story = {
  args: {
    openConceptId: 'zzbk101-c1',
    media: {
      poster: { uri: 'https://example.test/poster.webp', headers: {} },
      video: { uri: 'https://example.test/video.mp4', headers: {} },
    },
  },
};
export const Loading: Story = { args: { status: 'loading', plan: null } };
export const Failed: Story = { args: { status: 'failed', plan: null } };
export const NoPlan: Story = { args: { status: 'no-plan', plan: null } };
export const SwitcherOpen: Story = { args: { sheetOpen: true } };
export const LongLabels: Story = { args: { plan: LONG_PLAN, openConceptId: 'zzbk101-c1' } };
