import type { Meta, StoryObj } from '@storybook/react-native';

import { ReadableParagraphs } from './ReadableParagraphs';

const meta = {
  title: 'Plan/ReadableParagraphs',
  component: ReadableParagraphs,
  args: {
    text: "Think about the people you live with and see every day. Those people are your family. A family can have parents, grandparents, brothers, sisters and other elders. Elders are older people in your family. Dadaji is a grandfather, and Dadiji is a grandmother. Each person has a special name that shows how they are connected to you. Relatives may live in other places. They are related to us through our parents. So the main idea is simple: each name shows how a person belongs to you. Here is a second example from the story. Mausi means your mother's sister. In the book, Kusum Mausi is also a close friend of Bela's mother. Can you name the people in your own family, and what you call each one?",
  },
} satisfies Meta<typeof ReadableParagraphs>;

export default meta;

type Story = StoryObj<typeof meta>;

export const LongStepWithQuestion: Story = {};
export const OneSentence: Story = {
  args: {
    text: 'Do not think every relative lives in your house, because many live in other places.',
  },
};
export const Hindi: Story = {
  args: {
    text: 'अपने घर के लोगों के बारे में सोचिए जिनके साथ आप रोज़ रहते हैं। वे आपका परिवार हैं। परिवार में माता-पिता, दादा-दादी और भाई-बहन हो सकते हैं। क्या आप अपने परिवार के हर व्यक्ति का नाम बता सकते हैं?',
  },
};
