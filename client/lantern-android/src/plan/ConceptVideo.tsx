import { useState } from 'react';
import { Image, Pressable, View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { PlayIcon } from '../shared/ui/icons';
import { ConceptVideoPlayer } from './ConceptVideoPlayer';
import type { ConceptMedia } from './planApi';

type Props = { name: string; media: ConceptMedia };

export function ConceptVideo({ name, media }: Props) {
  const text = useStrings().plan;
  const [playing, setPlaying] = useState(false);
  const [failed, setFailed] = useState(false);

  if (failed) return null;

  if (playing) {
    return (
      <View className="overflow-hidden rounded-card bg-tile">
        <ConceptVideoPlayer
          source={media.video}
          label={text.playVideo(name)}
          onFailed={() => setFailed(true)}
        />
      </View>
    );
  }

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={text.playVideo(name)}
      onPress={() => setPlaying(true)}
      className="aspect-[9/10] w-full items-center justify-center overflow-hidden rounded-card bg-tile active:opacity-70"
    >
      <Image
        source={media.poster}
        testID="concept-poster"
        onError={() => setFailed(true)}
        resizeMode="contain"
        className="absolute inset-0"
      />
      <PlayIcon />
    </Pressable>
  );
}
