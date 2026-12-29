import type { Strings } from '../shared/i18n';
import type { Chapter } from './chaptersApi';

type ChaptersText = Strings['home']['chapters'];
type StateFacts = Pick<Chapter, 'state' | 'attemptCount' | 'conceptsChecked' | 'conceptCount'>;

function stateParts(text: ChaptersText, chapter: StateFacts) {
  const attempt = chapter.attemptCount > 1 ? text.attemptNumber(chapter.attemptCount) : null;
  return [text.states[chapter.state], attempt];
}

export function stateLine(text: ChaptersText, chapter: StateFacts) {
  return stateParts(text, chapter).filter(Boolean).join(' · ');
}

export function stateLineWithCount(text: ChaptersText, chapter: StateFacts) {
  const checked =
    chapter.state === 'planned' && chapter.conceptCount !== null
      ? text.conceptsChecked(chapter.conceptsChecked, chapter.conceptCount)
      : null;
  return [...stateParts(text, chapter), checked].filter(Boolean).join(' · ');
}
