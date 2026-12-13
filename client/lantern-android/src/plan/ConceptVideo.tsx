import { useState } from 'react';
import { Image, View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { useReduceMotion } from '../shared/ui/useReduceMotion';
import { ConceptVideoPlayer } from './ConceptVideoPlayer';
import type { ConceptMedia } from './planApi';
import { useVideoCache } from './videoCache';

type Props = { name: string; media: ConceptMedia };

export function ConceptVideo({ name, media }: Props) {
  const text = useStrings().plan;
  const reduceMotion = useReduceMotion();
  const cacheReady = useVideoCache();
  const [posterFailed, setPosterFailed] = useState(false);
  const [videoFailed, setVideoFailed] = useState(false);
  const plays = !videoFailed && !reduceMotion;

  if (posterFailed && !plays) return null;

  return (
    <View
      accessible
      accessibilityRole="image"
      accessibilityLabel={plays ? text.videoLooping(name) : text.videoPicture(name)}
      className="aspect-[9/10] w-full overflow-hidden rounded-card bg-tile"
    >
      {posterFailed ? null : (
        <Image
          testID="concept-poster"
          source={[media.poster]}
          onError={() => setPosterFailed(true)}
          resizeMode="contain"
          className="absolute inset-0"
        />
      )}
      {plays && cacheReady ? (
        <ConceptVideoPlayer source={media.video} onFailed={() => setVideoFailed(true)} />
      ) : null}
    </View>
  );
}
