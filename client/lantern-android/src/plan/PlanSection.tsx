import { Text, View } from 'react-native';

type Props = { label: string; text: string };

export function PlanSection({ label, text }: Props) {
  return (
    <View className="gap-1">
      <Text accessibilityRole="header" className="lantern-plan-label">
        {label}
      </Text>
      <Text className="lantern-paragraph">{text}</Text>
    </View>
  );
}
