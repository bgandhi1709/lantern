import { useEventListener } from 'expo';
import { VideoView, useVideoPlayer } from 'expo-video';

import type { MediaSource } from '../shared/api';

const VIDEO_FRAME = { width: '100%', height: '100%' } as const;

type Props = { source: MediaSource; onFailed: () => void };

export function ConceptVideoPlayer({ source, onFailed }: Props) {
  const player = useVideoPlayer(
    { uri: source.uri, headers: source.headers, useCaching: true },
    (created) => {
      created.loop = true;
      created.muted = true;
      created.play();
    },
  );
  useEventListener(player, 'statusChange', ({ status }) => {
    if (status === 'error') onFailed();
  });

  return (
    <VideoView player={player} nativeControls={false} contentFit="contain" style={VIDEO_FRAME} />
  );
}
