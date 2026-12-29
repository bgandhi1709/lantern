import { forwardAction } from './lessonActions';
import type { PlanStarted } from './lessonActions';

const LAST: { lastPage: boolean; hasNextConcept: boolean; started: PlanStarted } = {
  lastPage: true,
  hasNextConcept: true,
  started: 'started',
};

describe('what the forward button of a Concept does', () => {
  it('turns the page before the last one, started or not', () => {
    expect(forwardAction({ ...LAST, lastPage: false })).toBe('next');
    expect(forwardAction({ ...LAST, lastPage: false, started: 'not-started' })).toBe('next');
  });

  it('starts the Plan at the end of a Concept read before Start', () => {
    expect(forwardAction({ ...LAST, started: 'not-started' })).toBe('start');
    expect(forwardAction({ ...LAST, started: 'not-started', hasNextConcept: false })).toBe('start');
  });

  it('goes to the next Concept, or back to the Plan after the last one', () => {
    expect(forwardAction(LAST)).toBe('next-concept');
    expect(forwardAction({ ...LAST, hasNextConcept: false })).toBe('back-to-plan');
  });

  it('blocks nothing when what was done cannot be read', () => {
    expect(forwardAction({ ...LAST, started: 'unknown' })).toBe('next-concept');
  });
});
