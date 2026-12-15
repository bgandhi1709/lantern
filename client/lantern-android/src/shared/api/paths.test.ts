import { chapterPath, planProgressPath } from './paths';

describe('API paths', () => {
  it('escapes the Chapter id', () => {
    expect(chapterPath('c1', 'a/b')).toBe('/v1/children/c1/chapters/a%2Fb');
  });

  it('puts Plan progress under the Chapter', () => {
    expect(planProgressPath('c1', 'cemm101')).toBe(
      '/v1/children/c1/chapters/cemm101/plan/progress',
    );
  });
});
