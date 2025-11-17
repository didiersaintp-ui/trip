/**
 * Loading Spinner Component
 * Lottie animation for loading states
 */

import React from 'react';
import {View, StyleSheet} from 'react-native';
import LottieView from 'lottie-react-native';
import {Text} from './Text';
import {useTheme} from '@components/theme/ThemeProvider';

interface LoadingSpinnerProps {
  size?: 'small' | 'medium' | 'large';
  message?: string;
  fullScreen?: boolean;
}

const SIZES = {
  small: 50,
  medium: 100,
  large: 150,
};

export const LoadingSpinner: React.FC<LoadingSpinnerProps> = ({
  size = 'medium',
  message,
  fullScreen = false,
}) => {
  const {colors} = useTheme();
  const animationSize = SIZES[size];

  const content = (
    <View style={[styles.container, fullScreen && styles.fullScreen]}>
      <LottieView
        source={require('@assets/animations/loading.json')}
        autoPlay
        loop
        style={{width: animationSize, height: animationSize}}
      />
      {message && (
        <Text variant="body" style={[styles.message, {color: colors.textSecondary}]}>
          {message}
        </Text>
      )}
    </View>
  );

  return fullScreen ? (
    <View style={[styles.overlay, {backgroundColor: colors.background}]}>
      {content}
    </View>
  ) : (
    content
  );
};

const styles = StyleSheet.create({
  container: {
    alignItems: 'center',
    justifyContent: 'center',
    padding: 16,
  },
  fullScreen: {
    flex: 1,
  },
  overlay: {
    ...StyleSheet.absoluteFillObject,
    alignItems: 'center',
    justifyContent: 'center',
    zIndex: 9999,
  },
  message: {
    marginTop: 16,
    textAlign: 'center',
  },
});
