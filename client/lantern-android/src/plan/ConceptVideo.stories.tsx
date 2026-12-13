import type { Meta, StoryObj } from '@storybook/react-native';

import { ConceptVideo } from './ConceptVideo';

const meta = {
  title: 'Plan/ConceptVideo',
  component: ConceptVideo,
  args: {
    name: 'Equal shares',
    media: {
      poster: { uri: 'https://example.test/poster.webp', headers: {} },
      video: { uri: 'https://example.test/video.mp4', headers: {} },
    },
  },
} satisfies Meta<typeof ConceptVideo>;

export default meta;

type Story = StoryObj<typeof meta>;

export const PosterThatFailsToLoad: Story = {};
