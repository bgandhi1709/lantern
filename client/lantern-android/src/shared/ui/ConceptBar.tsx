import { Text, View } from 'react-native';
import Svg, { Rect } from 'react-native-svg';

import { useStrings } from '../i18n';
import { useColors } from '../theme';

const BAR_HEIGHT_PX = 10;
const LABEL_MIN_FONT_SCALE = 0.7;

type Props = { checked: number; total: number };

export function ConceptBar({ checked, total }: Props) {
  const text = useStrings().conceptProgress;
  const colors = useColors();
  const share = total > 0 ? Math.min(checked, total) / total : 0;

  return (
    <View
      accessible
      accessibilityRole="progressbar"
      accessibilityLabel={text.bar(checked, total)}
      accessibilityValue={{ min: 0, max: total, now: checked }}
      className="flex-row items-center gap-2.5"
    >
      <Text
        numberOfLines={1}
        adjustsFontSizeToFit
        minimumFontScale={LABEL_MIN_FONT_SCALE}
        className="w-16 lantern-chapter-meta"
      >
        {text.checked}
      </Text>
      <View className="flex-1">
        <Svg width="100%" height={BAR_HEIGHT_PX}>
          <Rect width="100%" height={BAR_HEIGHT_PX} rx={BAR_HEIGHT_PX / 2} fill={colors.track} />
          {share > 0 ? (
            <Rect
              width={`${share * 100}%`}
              height={BAR_HEIGHT_PX}
              rx={BAR_HEIGHT_PX / 2}
              fill={colors.primary}
            />
          ) : null}
        </Svg>
      </View>
      <Text className="min-w-13 text-right lantern-chapter-meta">
        {text.countOf(checked, total)}
      </Text>
    </View>
  );
}
