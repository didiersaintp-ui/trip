/**
 * Forgot Password Screen
 */

import React from 'react';
import {View, StyleSheet, ScrollView} from 'react-native';
import {useNavigation} from '@react-navigation/native';
import {Formik} from 'formik';
import * as Yup from 'yup';
import {Button, TextInput, Text} from '@components/ui';

const ForgotPasswordSchema = Yup.object().shape({
  email: Yup.string().email('Invalid email').required('Email is required'),
});

const ForgotPasswordScreen: React.FC = () => {
  const navigation = useNavigation();
  const [submitted, setSubmitted] = React.useState(false);

  const handleSubmit = async (values: {email: string}) => {
    // API call to send reset email
    setSubmitted(true);
  };

  if (submitted) {
    return (
      <View style={styles.container}>
        <View style={styles.successContainer}>
          <Text variant="h2" style={styles.successTitle}>
            Check Your Email
          </Text>
          <Text variant="body" style={styles.successMessage}>
            We've sent a password reset link to your email address.
          </Text>
          <Button variant="primary" onPress={() => navigation.goBack()}>
            Back to Login
          </Button>
        </View>
      </View>
    );
  }

  return (
    <ScrollView contentContainerStyle={styles.container}>
      <View style={styles.header}>
        <Text variant="h1" style={styles.title}>
          Forgot Password?
        </Text>
        <Text variant="body" style={styles.subtitle}>
          Enter your email to receive a reset link
        </Text>
      </View>

      <Formik
        initialValues={{email: ''}}
        validationSchema={ForgotPasswordSchema}
        onSubmit={handleSubmit}>
        {({handleChange, handleBlur, handleSubmit, values, errors, touched, isSubmitting}) => (
          <View style={styles.form}>
            <TextInput
              label="Email"
              placeholder="Enter your email"
              value={values.email}
              onChangeText={handleChange('email')}
              onBlur={handleBlur('email')}
              error={touched.email ? errors.email : undefined}
              autoCapitalize="none"
              keyboardType="email-address"
            />

            <Button
              variant="primary"
              onPress={handleSubmit as any}
              loading={isSubmitting}
              style={styles.submitButton}>
              Send Reset Link
            </Button>

            <Button variant="text" onPress={() => navigation.goBack()}>
              Back to Login
            </Button>
          </View>
        )}
      </Formik>
    </ScrollView>
  );
};

const styles = StyleSheet.create({
  container: {
    flexGrow: 1,
    paddingHorizontal: 24,
    paddingVertical: 40,
  },
  header: {
    marginBottom: 32,
  },
  title: {
    marginBottom: 8,
  },
  subtitle: {
    opacity: 0.7,
  },
  form: {
    gap: 16,
  },
  submitButton: {
    marginTop: 8,
  },
  successContainer: {
    flex: 1,
    justifyContent: 'center',
    alignItems: 'center',
    paddingHorizontal: 24,
  },
  successTitle: {
    marginBottom: 16,
    textAlign: 'center',
  },
  successMessage: {
    marginBottom: 32,
    textAlign: 'center',
    opacity: 0.7,
  },
});

export default ForgotPasswordScreen;
