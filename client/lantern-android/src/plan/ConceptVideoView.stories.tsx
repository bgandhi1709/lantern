import type { Meta, StoryObj } from '@storybook/react-native';
import { fn } from 'storybook/test';

import { ConceptVideoView } from './ConceptVideoView';

const meta = {
  title: 'Plan/ConceptVideoView',
  component: ConceptVideoView,
  args: {
    name: 'Equal shares',
    media: {
      poster: { uri: 'https://example.test/poster.webp', headers: {} },
      video: { uri: 'https://example.test/video.mp4', headers: {} },
    },
    plays: true,
    videoReady: true,
    posterFailed: false,
    onPosterFailed: fn(),
    onVideoFailed: fn(),
  },
} satisfies Meta<typeof ConceptVideoView>;

export default meta;

type Story = StoryObj<typeof meta>;

export const LoopingWithPoster: Story = {};
export const PosterOnlyForReducedMotionOrAFailedVideo: Story = { args: { plays: false } };
export const PosterFailedVideoOnly: Story = { args: { posterFailed: true } };
export const WaitingForTheCache: Story = { args: { videoReady: false } };
