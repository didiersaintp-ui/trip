/**
 * Button Component
 */

import React from 'react';
import {
  TouchableOpacity,
  Text,
  StyleSheet,
  ActivityIndicator,
  TouchableOpacityProps,
  ViewStyle,
  TextStyle,
} from 'react-native';
import {useTheme} from '@components/theme/ThemeProvider';

interface ButtonProps extends TouchableOpacityProps {
  variant?: 'primary' | 'secondary' | 'outline' | 'text';
  size?: 'sm' | 'md' | 'lg';
  loading?: boolean;
  children: React.ReactNode;
}

export const Button: React.FC<ButtonProps> = ({
  variant = 'primary',
  size = 'md',
  loading = false,
  disabled,
  children,
  style,
  ...props
}) => {
  const {colors, borderRadius, spacing} = useTheme();

  const buttonStyles: ViewStyle = {
    borderRadius: borderRadius.md,
    alignItems: 'center',
    justifyContent: 'center',
    flexDirection: 'row',
    ...getVariantStyles(variant, colors),
    ...getSizeStyles(size, spacing),
  };

  const textStyles: TextStyle = {
    fontWeight: '600',
    ...getTextStyles(variant, colors),
    ...getTextSizeStyles(size),
  };

  return (
    <TouchableOpacity
      style={[buttonStyles, disabled && styles.disabled, style]}
      disabled={disabled || loading}
      {...props}>
      {loading ? (
        <ActivityIndicator
          color={variant === 'primary' ? '#FFFFFF' : colors.primary}
          size="small"
        />
      ) : (
        <Text style={textStyles}>{children}</Text>
      )}
    </TouchableOpacity>
  );
};

const getVariantStyles = (variant: string, colors: any): ViewStyle => {
  switch (variant) {
    case 'primary':
      return {backgroundColor: colors.primary};
    case 'secondary':
      return {backgroundColor: colors.secondary};
    case 'outline':
      return {
        backgroundColor: 'transparent',
        borderWidth: 1,
        borderColor: colors.primary,
      };
    case 'text':
      return {backgroundColor: 'transparent'};
    default:
      return {backgroundColor: colors.primary};
  }
};

const getTextStyles = (variant: string, colors: any): TextStyle => {
  switch (variant) {
    case 'primary':
    case 'secondary':
      return {color: '#FFFFFF'};
    case 'outline':
    case 'text':
      return {color: colors.primary};
    default:
      return {color: '#FFFFFF'};
  }
};

const getSizeStyles = (size: string, spacing: any): ViewStyle => {
  switch (size) {
    case 'sm':
      return {paddingVertical: spacing.xs, paddingHorizontal: spacing.md};
    case 'lg':
      return {paddingVertical: spacing.md, paddingHorizontal: spacing.xl};
    default:
      return {paddingVertical: spacing.sm, paddingHorizontal: spacing.lg};
  }
};

const getTextSizeStyles = (size: string): TextStyle => {
  switch (size) {
    case 'sm':
      return {fontSize: 12};
    case 'lg':
      return {fontSize: 18};
    default:
      return {fontSize: 14};
  }
};

const styles = StyleSheet.create({
  disabled: {
    opacity: 0.5,
  },
});
