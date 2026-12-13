import { setVideoCacheSizeAsync } from 'expo-video';
import { useEffect, useState } from 'react';

const VIDEO_CACHE_BYTES = 100 * 1024 * 1024;

let limited: Promise<void> | null = null;

export function limitVideoCache() {
  limited ??= setVideoCacheSizeAsync(VIDEO_CACHE_BYTES).catch(() => undefined);
  return limited;
}

export function useVideoCache() {
  const [ready, setReady] = useState(false);

  useEffect(() => {
    let alive = true;
    limitVideoCache().then(() => alive && setReady(true));
    return () => {
      alive = false;
    };
  }, []);

  return ready;
}
