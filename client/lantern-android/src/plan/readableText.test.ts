import { readableText } from './readableText';

const EXPLAIN =
  "Think about the people you live with and see every day. Those people are your family. A family can have parents, grandparents, brothers, sisters and other elders. Elders are older people in your family. Dadaji is a grandfather, and Dadiji is a grandmother. Each person has a special name that shows how they are connected to you. Relatives may live in other places. They are related to us through our parents. So the main idea is simple: each name shows how a person belongs to you. Here is a second example from the story. Mausi means your mother's sister. In the book, Kusum Mausi is also a close friend of Bela's mother. Can you name the people in your own family, and what you call each one?";

describe('readableText', () => {
  it('breaks a long step into paragraphs of two sentences, with its closing question apart', () => {
    const { paragraphs, question } = readableText(EXPLAIN);

    expect(paragraphs).toHaveLength(6);
    expect(paragraphs[0]).toBe(
      'Think about the people you live with and see every day. Those people are your family.',
    );
    expect(paragraphs[5]).toBe(
      "Mausi means your mother's sister. In the book, Kusum Mausi is also a close friend of Bela's mother.",
    );
    expect(question).toBe(
      'Can you name the people in your own family, and what you call each one?',
    );
  });

  it('keeps a single sentence as it is, even a question', () => {
    expect(readableText('What is half of 8?')).toEqual({
      paragraphs: ['What is half of 8?'],
      question: null,
    });
  });

  it('does not break inside a number or before a lower-case word', () => {
    const { paragraphs } = readableText(
      'Pour 2.5 litres into the jug. Then see e.g. how full it is. Now try again.',
    );

    expect(paragraphs).toEqual([
      'Pour 2.5 litres into the jug. Then see e.g. how full it is.',
      'Now try again.',
    ]);
  });

  it('breaks Hindi at the danda', () => {
    const { paragraphs } = readableText('यह पहला वाक्य है। यह दूसरा है। यह तीसरा है।');

    expect(paragraphs).toEqual(['यह पहला वाक्य है। यह दूसरा है।', 'यह तीसरा है।']);
  });

  it('gives nothing for empty text', () => {
    expect(readableText('  ')).toEqual({ paragraphs: [], question: null });
  });
});
