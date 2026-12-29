import { Text, View } from 'react-native';

type Props = { label: string; on: boolean };

export function StageChip({ label, on }: Props) {
  return (
    <View
      className={`rounded-full border px-2.5 py-0.5 ${on ? 'border-primary bg-tile' : 'border-line bg-ground'}`}
    >
      <Text className={`font-inter-bold text-caption ${on ? 'text-primary-deep' : 'text-muted'}`}>
        {label}
      </Text>
    </View>
  );
}
