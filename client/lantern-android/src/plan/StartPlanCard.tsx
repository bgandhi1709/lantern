import { Text, View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { ErrorText } from '../shared/ui/ErrorText';

type Props = { failed: boolean };

export function StartPlanCard({ failed }: Props) {
  const text = useStrings().plan;

  return (
    <View className="mt-5 gap-3 rounded-card border-2 border-primary bg-card p-4">
      <Text accessibilityRole="header" className="lantern-item-title">
        {text.lesson.preview.heading}
      </Text>
      <Text className="lantern-intro-text">{text.lesson.preview.text}</Text>
      {failed ? <ErrorText>{text.start.failed}</ErrorText> : null}
    </View>
  );
}
