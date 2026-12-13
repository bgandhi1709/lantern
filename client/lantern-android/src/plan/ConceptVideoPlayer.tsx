import { useEventListener } from 'expo';
import { VideoView, useVideoPlayer } from 'expo-video';

import type { MediaSource } from '../shared/api';

const VIDEO_FRAME = { width: '100%', aspectRatio: 9 / 10 } as const;

type Props = { source: MediaSource; label: string; onFailed: () => void };

export function ConceptVideoPlayer({ source, label, onFailed }: Props) {
  const player = useVideoPlayer(
    { uri: source.uri, headers: source.headers, useCaching: false },
    (created) => created.play(),
  );
  useEventListener(player, 'statusChange', ({ status }) => {
    if (status === 'error') onFailed();
  });

  return (
    <VideoView
      player={player}
      accessibilityLabel={label}
      nativeControls
      contentFit="contain"
      style={VIDEO_FRAME}
    />
  );
}
