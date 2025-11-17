/**
 * Onboarding Screen
 * First-time user experience
 */

import React from 'react';
import {View, StyleSheet, ScrollView, Dimensions} from 'react-native';
import {useNavigation} from '@react-navigation/native';
import {Button, Text} from '@components/ui';
import {useTheme} from '@components/theme/ThemeProvider';

const {width} = Dimensions.get('window');

const onboardingSteps = [
  {
    title: 'Welcome to MaaS',
    description: 'Your all-in-one mobility solution for seamless travel',
    image: 'map-marker-multiple',
  },
  {
    title: 'Find the Best Routes',
    description: 'Compare multiple transport options and choose what works best for you',
    image: 'routes',
  },
  {
    title: 'Book & Pay Easily',
    description: 'Book tickets and pay securely all in one place',
    image: 'credit-card',
  },
];

const OnboardingScreen: React.FC = () => {
  const navigation = useNavigation();
  const {colors} = useTheme();
  const [currentStep, setCurrentStep] = React.useState(0);

  const handleNext = () => {
    if (currentStep < onboardingSteps.length - 1) {
      setCurrentStep(currentStep + 1);
    } else {
      navigation.navigate('Auth' as never);
    }
  };

  const handleSkip = () => {
    navigation.navigate('Auth' as never);
  };

  return (
    <View style={[styles.container, {backgroundColor: colors.background}]}>
      <ScrollView contentContainerStyle={styles.scrollContent}>
        <View style={styles.stepContainer}>
          <Text variant="h1" style={styles.title}>
            {onboardingSteps[currentStep].title}
          </Text>
          <Text variant="body" style={styles.description}>
            {onboardingSteps[currentStep].description}
          </Text>
        </View>
      </ScrollView>

      <View style={styles.footer}>
        <View style={styles.pagination}>
          {onboardingSteps.map((_, index) => (
            <View
              key={index}
              style={[
                styles.paginationDot,
                {backgroundColor: index === currentStep ? colors.primary : colors.border},
              ]}
            />
          ))}
        </View>

        <View style={styles.actions}>
          <Button variant="text" onPress={handleSkip}>
            Skip
          </Button>
          <Button variant="primary" onPress={handleNext}>
            {currentStep === onboardingSteps.length - 1 ? 'Get Started' : 'Next'}
          </Button>
        </View>
      </View>
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    flex: 1,
  },
  scrollContent: {
    flexGrow: 1,
    justifyContent: 'center',
    paddingHorizontal: 24,
  },
  stepContainer: {
    alignItems: 'center',
  },
  title: {
    textAlign: 'center',
    marginBottom: 16,
  },
  description: {
    textAlign: 'center',
    marginBottom: 32,
  },
  footer: {
    paddingHorizontal: 24,
    paddingBottom: 24,
  },
  pagination: {
    flexDirection: 'row',
    justifyContent: 'center',
    marginBottom: 24,
  },
  paginationDot: {
    width: 8,
    height: 8,
    borderRadius: 4,
    marginHorizontal: 4,
  },
  actions: {
    flexDirection: 'row',
    justifyContent: 'space-between',
  },
});

export default OnboardingScreen;
