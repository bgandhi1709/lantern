import { Pressable, Text, View } from 'react-native';

import { ChevronRightIcon } from '../home';
import { useStrings } from '../shared/i18n';
import type { ConceptStage, PlanConcept } from './planApi';
import { StageChip } from './StageChip';

type Props = {
  concept: PlanConcept;
  stage: ConceptStage | null;
  current: boolean;
  onOpen: () => void;
};

export function ConceptRow({ concept, stage, current, onOpen }: Props) {
  const text = useStrings().plan;
  const stageWords = stage ? text.conceptStage(stage.checked) : null;
  const label = [
    text.conceptRow(concept.number, concept.name),
    stageWords,
    current ? text.current : null,
  ]
    .filter(Boolean)
    .join(', ');

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={label}
      accessibilityHint={text.openConcept}
      onPress={onOpen}
      className={`min-h-16 flex-row items-center gap-3 px-4 py-3 active:opacity-70 ${current ? 'rounded-card border-2 border-primary bg-card' : 'lantern-card'}`}
    >
      <View
        importantForAccessibility="no-hide-descendants"
        className="size-8 items-center justify-center rounded-full bg-tile"
      >
        <Text className="lantern-chapter-meta">{concept.number}</Text>
      </View>
      <View className="flex-1 gap-1">
        <Text className="lantern-label">{concept.name}</Text>
        {stage ? (
          <View importantForAccessibility="no-hide-descendants" className="flex-row gap-1.5">
            <StageChip label={text.stageChip(stage.checked)} on={stage.checked} />
          </View>
        ) : (
          <Text numberOfLines={2} className="lantern-hint">
            {concept.summary}
          </Text>
        )}
      </View>
      <ChevronRightIcon />
    </Pressable>
  );
}
