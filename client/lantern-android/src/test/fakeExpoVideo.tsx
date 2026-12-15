import { useState } from 'react';
import { View } from 'react-native';

type Listener = (payload: { status: string }) => void;

const listeners = new Set<Listener>();

export const lastPlayer: {
  current: { loop: boolean; muted: boolean; play: jest.Mock; pause: jest.Mock } | null;
} = {
  current: null,
};

export const playerStatus = (status: string) =>
  listeners.forEach((listener) => listener({ status }));

export const playersCreated = { count: 0 };

export const useVideoPlayer = jest.fn((_source: unknown, setup?: (player: unknown) => void) => {
  const [player] = useState(() => {
    const created = {
      loop: false,
      muted: false,
      play: jest.fn(),
      pause: jest.fn(),
      addListener: (_event: string, listener: Listener) => {
        listeners.add(listener);
        return { remove: () => listeners.delete(listener) };
      },
    };
    setup?.(created);
    playersCreated.count += 1;
    lastPlayer.current = created;
    return created;
  });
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
