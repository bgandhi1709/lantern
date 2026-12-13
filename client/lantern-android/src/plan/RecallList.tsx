import { Text, View } from 'react-native';

import { useStrings } from '../shared/i18n';
import type { PlanConcept } from './planApi';

type Props = { recall: PlanConcept['recall'] };

export function RecallList({ recall }: Props) {
  const text = useStrings().plan;

  return (
    <View className="gap-2">
      <Text accessibilityRole="header" className="lantern-chapter-meta">
        {text.sections.recall} <Text className="lantern-hint">{text.notScored}</Text>
      </Text>
      {recall.map((item, index) => (
        <View key={index} className="gap-1 rounded-control bg-tile p-3">
          <Text className="lantern-label">{item.question}</Text>
          <Text className="lantern-paragraph">{text.answer(item.answer)}</Text>
          {item.tryAtHome ? (
            <Text className="lantern-hint">{text.tryAtHome(item.tryAtHome)}</Text>
          ) : null}
        </View>
      ))}
    </View>
  );
}
