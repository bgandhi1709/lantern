import { useState } from 'react';

import { useReduceMotion } from '../shared/ui/useReduceMotion';
import { ConceptVideoView } from './ConceptVideoView';
import type { ConceptMedia } from './planApi';
import { useVideoCache } from './videoCache';

type Props = { name: string; media: ConceptMedia; paused?: boolean };

export function ConceptVideo({ name, media, paused = false }: Props) {
  const reduceMotion = useReduceMotion();
  const cacheReady = useVideoCache();
  const [posterFailed, setPosterFailed] = useState(false);
  const [videoFailed, setVideoFailed] = useState(false);

  return (
    <ConceptVideoView
      name={name}
      media={media}
      plays={!videoFailed && !reduceMotion}
      paused={paused}
      videoReady={cacheReady}
      posterFailed={posterFailed}
      onPosterFailed={() => setPosterFailed(true)}
      onVideoFailed={() => setVideoFailed(true)}
    />
  );
}
