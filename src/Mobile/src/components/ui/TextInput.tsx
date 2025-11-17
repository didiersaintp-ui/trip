/**
 * TextInput Component
 */

import React from 'react';
import {View, TextInput as RNTextInput, TextInputProps as RNTextInputProps, StyleSheet} from 'react-native';
import {Text} from './Text';
import {useTheme} from '@components/theme/ThemeProvider';

interface TextInputProps extends RNTextInputProps {
  label?: string;
  error?: string;
}

export const TextInput: React.FC<TextInputProps> = ({label, error, style, ...props}) => {
  const {colors, borderRadius, spacing} = useTheme();

  return (
    <View style={styles.container}>
      {label && (
        <Text variant="caption" style={styles.label}>
          {label}
        </Text>
      )}
      <RNTextInput
        style={[
          styles.input,
          {
            borderColor: error ? colors.error : colors.border,
            borderRadius: borderRadius.md,
            paddingHorizontal: spacing.md,
            paddingVertical: spacing.sm,
            color: colors.text,
            backgroundColor: colors.surface,
          },
          style,
        ]}
        placeholderTextColor={colors.textSecondary}
        {...props}
      />
      {error && (
        <Text variant="caption" color={colors.error} style={styles.error}>
          {error}
        </Text>
      )}
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    marginBottom: 8,
  },
  label: {
    marginBottom: 4,
  },
  input: {
    borderWidth: 1,
    fontSize: 14,
  },
  error: {
    marginTop: 4,
  },
});
