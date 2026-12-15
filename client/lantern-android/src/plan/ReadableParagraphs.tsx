import { useMemo } from 'react';
import { Text, View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { PlanSection } from './PlanSection';
import { readableText } from './readableText';

type Props = { text: string };

export function ReadableParagraphs({ text }: Props) {
  const strings = useStrings().plan.lesson;
  const { paragraphs, question } = useMemo(() => readableText(text), [text]);

  return (
    <View className="gap-3">
      {paragraphs.map((paragraph, index) => (
        <Text key={index} className="font-inter-medium text-lead text-ink">
          {paragraph}
        </Text>
      ))}
      {question ? <PlanSection label={strings.askYourChild} text={question} /> : null}
    </View>
  );
}
