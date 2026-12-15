import { Image, View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { ConceptVideoPlayer } from './ConceptVideoPlayer';
import type { ConceptMedia } from './planApi';

type Props = {
  name: string;
  media: ConceptMedia;
  plays: boolean;
  paused?: boolean;
  videoReady: boolean;
  posterFailed: boolean;
  onPosterFailed: () => void;
  onVideoFailed: () => void;
};

export function ConceptVideoView(props: Props) {
  const text = useStrings().plan;
  const { name, media, plays, posterFailed } = props;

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
          onError={props.onPosterFailed}
          resizeMode="contain"
          className="absolute inset-0"
        />
      )}
      {plays && props.videoReady ? (
        <ConceptVideoPlayer
          source={media.video}
          paused={props.paused ?? false}
          onFailed={props.onVideoFailed}
        />
      ) : null}
    </View>
  );
}
