import { ActivityIndicator, Text, View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { useColors } from '../shared/theme';
import { PrimaryButton } from '../shared/ui/PrimaryButton';
import type { PlanStatus } from './usePlanRequest';

type Props = { status: PlanStatus; onTryAgain: () => void };

export function PlanStatusView({ status, onTryAgain }: Props) {
  const strings = useStrings();
  const text = strings.plan;
  const colors = useColors();

  if (status === 'loading') {
    return (
      <View
        accessible
        accessibilityLiveRegion="polite"
        accessibilityLabel={text.loading}
        className="flex-row items-center gap-3 py-4"
      >
        <ActivityIndicator color={colors.accent} />
        <Text className="shrink lantern-hint">{text.loading}</Text>
      </View>
    );
  }
  if (status === 'no-plan') {
    return <Text className="lantern-card-padded lantern-intro-text">{text.noPlan}</Text>;
  }
  if (status === 'failed') {
    return (
      <View className="items-start gap-3 py-2">
        <Text accessibilityLiveRegion="polite" className="lantern-error-message">
          {text.failed}
        </Text>
        <PrimaryButton label={strings.home.tryAgain} onPress={onTryAgain} />
      </View>
    );
  }
  return null;
}
