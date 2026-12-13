import { View } from 'react-native';

type Listener = (payload: { status: string }) => void;

const listeners = new Set<Listener>();

export const playerStatus = (status: string) =>
  listeners.forEach((listener) => listener({ status }));

export const useVideoPlayer = jest.fn((_source: unknown, setup?: (player: unknown) => void) => {
  const player = {
    play: jest.fn(),
    addListener: (_event: string, listener: Listener) => {
      listeners.add(listener);
      return { remove: () => listeners.delete(listener) };
    },
  };
  setup?.(player);
  return player;
});

export function VideoView({ accessibilityLabel }: { accessibilityLabel?: string }) {
  return <View testID="concept-video" accessibilityLabel={accessibilityLabel} />;
}
