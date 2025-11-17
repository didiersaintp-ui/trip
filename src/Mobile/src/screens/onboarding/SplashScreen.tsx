/**
 * Splash Screen
 * Shown while app is loading
 */

import React from 'react';
import {View, StyleSheet, ActivityIndicator} from 'react-native';
import {Text} from '@components/ui';
import {useTheme} from '@components/theme/ThemeProvider';

const SplashScreen: React.FC = () => {
  const {colors} = useTheme();

  return (
    <View style={[styles.container, {backgroundColor: colors.primary}]}>
      <Text variant="h1" style={styles.title}>
        MaaS
      </Text>
      <Text variant="subtitle" style={styles.subtitle}>
        Mobility as a Service
      </Text>
      <ActivityIndicator size="large" color="#FFFFFF" style={styles.loader} />
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    flex: 1,
    justifyContent: 'center',
    alignItems: 'center',
  },
  title: {
    color: '#FFFFFF',
    fontSize: 48,
    fontWeight: 'bold',
    marginBottom: 8,
  },
  subtitle: {
    color: '#FFFFFF',
    fontSize: 16,
    marginBottom: 40,
  },
  loader: {
    marginTop: 20,
  },
});

export default SplashScreen;
