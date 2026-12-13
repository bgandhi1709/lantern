import type { Meta, StoryObj } from '@storybook/react-native';

import { SHARING_PLAN } from '../test/planFixtures';
import { ConceptDetails } from './ConceptDetails';

const meta = {
  title: 'Plan/ConceptDetails',
  component: ConceptDetails,
  args: { concept: SHARING_PLAN.concepts[1], media: null },
} satisfies Meta<typeof ConceptDetails>;

export default meta;

type Story = StoryObj<typeof meta>;

export const TextOnly: Story = {};
export const WithVideo: Story = {
  args: {
    concept: SHARING_PLAN.concepts[0],
    media: {
      poster: { uri: 'https://example.test/poster.webp', headers: {} },
      video: { uri: 'https://example.test/video.mp4', headers: {} },
    },
  },
};
export const VideoNotLoadedYet: Story = { args: { concept: SHARING_PLAN.concepts[0] } };
