/**
 * Text Component
 */

import React from 'react';
import {Text as RNText, TextProps as RNTextProps, StyleSheet} from 'react-native';
import {useTheme} from '@components/theme/ThemeProvider';

interface TextProps extends RNTextProps {
  variant?: 'h1' | 'h2' | 'h3' | 'h4' | 'subtitle' | 'body' | 'caption' | 'button';
  color?: string;
}

export const Text: React.FC<TextProps> = ({variant = 'body', color, style, ...props}) => {
  const {colors, typography} = useTheme();

  const textStyle = [
    styles.base,
    {color: color || colors.text},
    getVariantStyle(variant, typography),
    style,
  ];

  return <RNText style={textStyle} {...props} />;
};

const getVariantStyle = (variant: string, typography: any) => {
  switch (variant) {
    case 'h1':
      return {fontSize: 32, fontWeight: 'bold' as const};
    case 'h2':
      return {fontSize: 24, fontWeight: 'bold' as const};
    case 'h3':
      return {fontSize: 20, fontWeight: '600' as const};
    case 'h4':
      return {fontSize: 18, fontWeight: '600' as const};
    case 'subtitle':
      return {fontSize: 16, fontWeight: '500' as const};
    case 'body':
      return {fontSize: 14, fontWeight: '400' as const};
    case 'caption':
      return {fontSize: 12, fontWeight: '400' as const};
    case 'button':
      return {fontSize: 14, fontWeight: '600' as const};
    default:
      return {fontSize: 14, fontWeight: '400' as const};
  }
};

const styles = StyleSheet.create({
  base: {
    fontFamily: 'System',
  },
});
