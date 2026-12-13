import { View } from 'react-native';

type Listener = (payload: { status: string }) => void;

const listeners = new Set<Listener>();

export const lastPlayer: { current: { loop: boolean; muted: boolean; play: jest.Mock } | null } = {
  current: null,
};

export const playerStatus = (status: string) =>
  listeners.forEach((listener) => listener({ status }));

export const useVideoPlayer = jest.fn((_source: unknown, setup?: (player: unknown) => void) => {
  const player = {
    loop: false,
    muted: false,
    play: jest.fn(),
    addListener: (_event: string, listener: Listener) => {
      listeners.add(listener);
      return { remove: () => listeners.delete(listener) };
    },
  };
  setup?.(player);
  lastPlayer.current = player;
  return player;
});

export function VideoView() {
  return <View testID="concept-video" />;
}

export const setVideoCacheSizeAsync = jest.fn(async (_bytes: number) => undefined);

export const createVideoPlayer = jest.fn(
  (source: { uri: string; headers?: Record<string, string>; useCaching?: boolean }) => ({
    uri: source.uri,
    status: 'readyToPlay',
    duration: 28,
    bufferedPosition: 28,
    release: jest.fn(),
  }),
);
