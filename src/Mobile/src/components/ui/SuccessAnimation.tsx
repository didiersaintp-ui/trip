/**
 * Success Animation Component
 * Lottie animation for success states
 */

import React, {useEffect, useRef} from 'react';
import {View, StyleSheet, Animated} from 'react-native';
import LottieView from 'lottie-react-native';
import {Text} from './Text';
import {useTheme} from '@components/theme/ThemeProvider';

interface SuccessAnimationProps {
  title: string;
  message?: string;
  onComplete?: () => void;
  autoClose?: boolean;
  autoCloseDelay?: number;
}

export const SuccessAnimation: React.FC<SuccessAnimationProps> = ({
  title,
  message,
  onComplete,
  autoClose = false,
  autoCloseDelay = 2000,
}) => {
  const {colors} = useTheme();
  const opacity = useRef(new Animated.Value(0)).current;
  const scale = useRef(new Animated.Value(0.8)).current;

  useEffect(() => {
    Animated.parallel([
      Animated.timing(opacity, {
        toValue: 1,
        duration: 300,
        useNativeDriver: true,
      }),
      Animated.spring(scale, {
        toValue: 1,
        friction: 8,
        tension: 40,
        useNativeDriver: true,
      }),
    ]).start();

    if (autoClose && onComplete) {
      const timer = setTimeout(onComplete, autoCloseDelay);
      return () => clearTimeout(timer);
    }
  }, []);

  return (
    <View style={styles.overlay}>
      <Animated.View
        style={[
          styles.container,
          {
            opacity,
            transform: [{scale}],
            backgroundColor: colors.surface,
          },
        ]}
      >
        <LottieView
          source={require('@assets/animations/success.json')}
          autoPlay
          loop={false}
          style={styles.animation}
          onAnimationFinish={() => {
            if (!autoClose && onComplete) {
              onComplete();
            }
          }}
        />
        <Text variant="h2" style={styles.title}>
          {title}
        </Text>
        {message && (
          <Text variant="body" style={[styles.message, {color: colors.textSecondary}]}>
            {message}
          </Text>
        )}
      </Animated.View>
    </View>
  );
};

const styles = StyleSheet.create({
  overlay: {
    ...StyleSheet.absoluteFillObject,
    backgroundColor: 'rgba(0, 0, 0, 0.5)',
    justifyContent: 'center',
    alignItems: 'center',
    zIndex: 9999,
  },
  container: {
    width: '80%',
    maxWidth: 300,
    padding: 32,
    borderRadius: 16,
    alignItems: 'center',
    shadowColor: '#000',
    shadowOffset: {width: 0, height: 4},
    shadowOpacity: 0.3,
    shadowRadius: 8,
    elevation: 8,
  },
  animation: {
    width: 120,
    height: 120,
    marginBottom: 16,
  },
  title: {
    textAlign: 'center',
    marginBottom: 8,
  },
  message: {
    textAlign: 'center',
  },
});
