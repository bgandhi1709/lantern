import { createVideoPlayer } from 'expo-video';
import type { VideoPlayer } from 'expo-video';

import type { MediaSource } from '../shared/api';
import { limitVideoCache } from './videoCache';

const CHECK_EVERY_MS = 250;
const GIVE_UP_AFTER_MS = 15_000;
const END_SLACK_SECONDS = 0.1;

function fullyBuffered(player: VideoPlayer) {
  return player.duration > 0 && player.bufferedPosition >= player.duration - END_SLACK_SECONDS;
}

function bufferedOrDone(player: VideoPlayer, stopped: () => boolean) {
  const started = Date.now();
  return new Promise<void>((resolve) => {
    const timer = setInterval(() => {
      const done =
        stopped() ||
        player.status === 'error' ||
        fullyBuffered(player) ||
        Date.now() - started > GIVE_UP_AFTER_MS;
      if (!done) return;
      clearInterval(timer);
      resolve();
    }, CHECK_EVERY_MS);
  });
}

export async function prefetchVideos(
  sources: () => Promise<MediaSource[]>,
  stopped: () => boolean,
) {
  await limitVideoCache();
  const videos = await sources();
  for (const video of videos) {
    if (stopped()) return;
    const player = createVideoPlayer({ uri: video.uri, headers: video.headers, useCaching: true });
    try {
      await bufferedOrDone(player, stopped);
    } finally {
      player.release();
    }
  }
}
