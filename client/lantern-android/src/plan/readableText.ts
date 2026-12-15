const ENDS_SENTENCE = /[.!?।]["'”’)\]]*\s+(?=[^a-z0-9\s])/g;
const SENTENCES_PER_PARAGRAPH = 2;

export type ReadableText = { paragraphs: string[]; question: string | null };

function sentencesOf(text: string): string[] {
  const sentences: string[] = [];
  let start = 0;
  for (const end of text.matchAll(ENDS_SENTENCE)) {
    const stop = (end.index ?? 0) + end[0].length;
    sentences.push(text.slice(start, stop).trim());
    start = stop;
  }
  const rest = text.slice(start).trim();
  return rest ? [...sentences, rest] : sentences;
}

export function readableText(text: string): ReadableText {
  const sentences = sentencesOf(text.replace(/\s+/g, ' ').trim());
  const last = sentences[sentences.length - 1];
  const question = sentences.length > 1 && last.endsWith('?') ? last : null;
  const body = question ? sentences.slice(0, -1) : sentences;
  const paragraphs: string[] = [];
  for (let start = 0; start < body.length; start += SENTENCES_PER_PARAGRAPH) {
    paragraphs.push(body.slice(start, start + SENTENCES_PER_PARAGRAPH).join(' '));
  }
  return { paragraphs, question };
}
