/**
 * Card Component
 */

import React from 'react';
import {View, ViewProps, StyleSheet} from 'react-native';
import {useTheme} from '@components/theme/ThemeProvider';

interface CardProps extends ViewProps {}

export const Card: React.FC<CardProps> = ({style, children, ...props}) => {
  const {colors, borderRadius, shadows} = useTheme();

  return (
    <View
      style={[
        styles.card,
        {
          backgroundColor: colors.surface,
          borderRadius: borderRadius.lg,
          ...shadows.sm,
        },
        style,
      ]}
      {...props}>
      {children}
    </View>
  );
};

const styles = StyleSheet.create({
  card: {
    padding: 16,
  },
});
