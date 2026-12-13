import { Pressable, Text, View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { ChevronDownIcon } from '../shared/ui/icons';
import { ConceptDetails } from './ConceptDetails';
import type { ConceptMedia, PlanConcept } from './planApi';

type Props = {
  concept: PlanConcept;
  open: boolean;
  media: ConceptMedia | null;
  onToggle: () => void;
};

export function ConceptRow({ concept, open, media, onToggle }: Props) {
  const text = useStrings().plan;

  return (
    <View className="overflow-hidden lantern-card">
      <Pressable
        accessibilityRole="button"
        accessibilityState={{ expanded: open }}
        accessibilityLabel={text.conceptRow(concept.number, concept.name)}
        accessibilityHint={open ? text.close : text.open}
        onPress={onToggle}
        className="min-h-16 flex-row items-center gap-3 px-4 py-3 active:opacity-70"
      >
        <View
          importantForAccessibility="no-hide-descendants"
          className="size-8 items-center justify-center rounded-full bg-tile"
        >
          <Text className="lantern-chapter-meta">{concept.number}</Text>
        </View>
        <Text className="flex-1 lantern-label">{concept.name}</Text>
        <View className={open ? 'rotate-180' : ''}>
          <ChevronDownIcon />
        </View>
      </Pressable>
      {open ? <ConceptDetails concept={concept} media={media} /> : null}
    </View>
  );
}
