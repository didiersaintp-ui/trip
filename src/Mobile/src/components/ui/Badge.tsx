/**
 * Badge Component
 */

import React from 'react';
import {View, StyleSheet, ViewStyle} from 'react-native';
import {Text} from './Text';
import {useTheme} from '@components/theme/ThemeProvider';

interface BadgeProps {
  variant?: 'default' | 'primary' | 'success' | 'warning' | 'error' | 'outline';
  text: string;
  style?: ViewStyle;
}

export const Badge: React.FC<BadgeProps> = ({variant = 'default', text, style}) => {
  const {colors, borderRadius} = useTheme();

  const backgroundColor = getBackgroundColor(variant, colors);
  const textColor = getTextColor(variant, colors);
  const borderColor = variant === 'outline' ? colors.border : undefined;

  return (
    <View
      style={[
        styles.badge,
        {
          backgroundColor,
          borderRadius: borderRadius.sm,
          borderWidth: variant === 'outline' ? 1 : 0,
          borderColor,
        },
        style,
      ]}>
      <Text variant="caption" color={textColor} style={styles.text}>
        {text}
      </Text>
    </View>
  );
};

const getBackgroundColor = (variant: string, colors: any): string => {
  switch (variant) {
    case 'primary':
      return colors.primary + '20';
    case 'success':
      return colors.success + '20';
    case 'warning':
      return colors.warning + '20';
    case 'error':
      return colors.error + '20';
    case 'outline':
      return 'transparent';
    default:
      return colors.border;
  }
};

const getTextColor = (variant: string, colors: any): string => {
  switch (variant) {
    case 'primary':
      return colors.primary;
    case 'success':
      return colors.success;
    case 'warning':
      return colors.warning;
    case 'error':
      return colors.error;
    default:
      return colors.text;
  }
};

const styles = StyleSheet.create({
  badge: {
    paddingHorizontal: 8,
    paddingVertical: 4,
    alignSelf: 'flex-start',
  },
  text: {
    fontSize: 10,
    fontWeight: '600',
  },
});
