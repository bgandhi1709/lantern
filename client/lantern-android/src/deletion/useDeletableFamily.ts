import { useEffect, useState } from 'react';

import { fetchSignedInFamily } from '../home';
import type { HomeChild } from '../home';

export type FamilyState =
  { status: 'loading' } | { status: 'failed' } | { status: 'ready'; children: HomeChild[] };

export const childrenOf = (family: FamilyState) =>
  family.status === 'ready' ? family.children : [];

export function useDeletableFamily() {
  const [family, setFamily] = useState<FamilyState>({ status: 'loading' });

  useEffect(() => {
    let cancelled = false;
    fetchSignedInFamily().then(
      ({ children }) => !cancelled && setFamily({ status: 'ready', children }),
      () => !cancelled && setFamily({ status: 'failed' }),
    );
    return () => {
      cancelled = true;
    };
  }, []);

  return family;
}
