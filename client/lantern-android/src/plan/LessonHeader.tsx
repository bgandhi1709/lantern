import { Pressable, Text, View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { CloseIcon } from '../shared/ui/icons';

type Props = {
  name: string;
  conceptNumber: number;
  conceptTotal: number;
  page: number;
  pageTotal: number;
  onClose: () => void;
};

export function LessonHeader({
  name,
  conceptNumber,
  conceptTotal,
  page,
  pageTotal,
  onClose,
}: Props) {
  const text = useStrings().plan.lesson;

  return (
    <View className="gap-2.5 pb-1 pl-1 pr-4 pt-2">
      <View className="flex-row items-center gap-1">
        <Pressable
          accessibilityRole="button"
          accessibilityLabel={text.close}
          onPress={onClose}
          className="size-12 items-center justify-center active:opacity-70"
        >
          <CloseIcon />
        </Pressable>
        <View className="flex-1">
          <Text className="lantern-chapter-meta">
            {text.conceptOf(conceptNumber, conceptTotal)}
          </Text>
          <Text accessibilityRole="header" numberOfLines={2} className="lantern-label">
            {name}
          </Text>
        </View>
      </View>
      <View
        accessible
        accessibilityRole="progressbar"
        accessibilityLabel={text.pageOf(page + 1, pageTotal)}
        className="ml-3 flex-row gap-1.5"
      >
        {Array.from({ length: pageTotal }, (_, index) => (
          <View
            key={index}
            className={`h-1.5 flex-1 rounded-full ${index <= page ? 'bg-primary' : 'bg-track'}`}
          />
        ))}
      </View>
    </View>
  );
}
