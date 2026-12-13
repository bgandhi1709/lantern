import { unlockText } from '../shared/crypto';
import { getParent } from '../shared/session';
import { readFamilyKey } from '../shared/storage';
import { fetchFamily } from './homeApi';
import type { HomeChild } from './useHome';

export class FamilyKeyMissingError extends Error {
  constructor() {
    super('This phone does not hold the Family key.');
    this.name = 'FamilyKeyMissingError';
  }
}

export async function fetchUnlockedFamily(familyKey: string) {
  const { board, children } = await fetchFamily();
  return {
    board,
    children: children.map((row): HomeChild => ({
      id: row.childId,
      name: unlockText(familyKey, row.name),
      classLevel: row.classLevel,
    })),
  };
}

export async function fetchSignedInFamily() {
  const familyKey = await readFamilyKey(getParent().uid);
  if (!familyKey) throw new FamilyKeyMissingError();
  return fetchUnlockedFamily(familyKey);
}
