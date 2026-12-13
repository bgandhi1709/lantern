import { Pressable, Text, View } from 'react-native';

import { ChevronRightIcon } from '../home';
import { useStrings } from '../shared/i18n';
import type { PlanConcept } from './planApi';

type Props = { concept: PlanConcept; onOpen: () => void };

export function ConceptRow({ concept, onOpen }: Props) {
  const text = useStrings().plan;

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={text.conceptRow(concept.number, concept.name)}
      accessibilityHint={text.openConcept}
      onPress={onOpen}
      className="min-h-16 flex-row items-center gap-3 lantern-card px-4 py-3 active:opacity-70"
    >
      <View
        importantForAccessibility="no-hide-descendants"
        className="size-8 items-center justify-center rounded-full bg-tile"
      >
        <Text className="lantern-chapter-meta">{concept.number}</Text>
      </View>
      <View className="flex-1 gap-1">
        <Text className="lantern-label">{concept.name}</Text>
        <Text numberOfLines={2} className="lantern-hint">
          {concept.summary}
        </Text>
      </View>
      <ChevronRightIcon />
    </Pressable>
  );
}
