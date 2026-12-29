import { useIsFocused } from 'expo-router';
import { useEffect, useRef } from 'react';

import { progressVersion } from './progressChanges';

export function useReloadOnProgressChange(enabled: boolean, reload: () => void) {
  const focused = useIsFocused();
  const seen = useRef(progressVersion());

  useEffect(() => {
    if (!focused || !enabled) return;
    const now = progressVersion();
    if (now === seen.current) return;
    seen.current = now;
    reload();
  }, [focused, enabled, reload]);

  return () => {
    seen.current = progressVersion();
  };
}
