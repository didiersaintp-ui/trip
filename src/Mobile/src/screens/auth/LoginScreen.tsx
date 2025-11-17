/**
 * Login Screen
 */

import React from 'react';
import {View, StyleSheet, ScrollView, KeyboardAvoidingView, Platform} from 'react-native';
import {useNavigation} from '@react-navigation/native';
import {Formik} from 'formik';
import * as Yup from 'yup';
import {Button, TextInput, Text} from '@components/ui';
import {useTheme} from '@components/theme/ThemeProvider';
import {useAppDispatch} from '@store/hooks';
import {login} from '@store/slices/authSlice';
import {AuthStackScreenProps} from '@types/navigation.types';

const LoginSchema = Yup.object().shape({
  email: Yup.string().email('Invalid email').required('Email is required'),
  password: Yup.string().min(6, 'Too short').required('Password is required'),
});

type Props = AuthStackScreenProps<'Login'>;

const LoginScreen: React.FC<Props> = () => {
  const navigation = useNavigation();
  const {colors} = useTheme();
  const dispatch = useAppDispatch();

  const handleLogin = async (values: {email: string; password: string}) => {
    try {
      await dispatch(login(values)).unwrap();
    } catch (error) {
      console.error('Login failed:', error);
    }
  };

  return (
    <KeyboardAvoidingView
      style={styles.container}
      behavior={Platform.OS === 'ios' ? 'padding' : 'height'}>
      <ScrollView contentContainerStyle={styles.scrollContent}>
        <View style={styles.header}>
          <Text variant="h1" style={styles.title}>
            Welcome Back
          </Text>
          <Text variant="body" style={styles.subtitle}>
            Sign in to continue
          </Text>
        </View>

        <Formik
          initialValues={{email: '', password: ''}}
          validationSchema={LoginSchema}
          onSubmit={handleLogin}>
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
                textContentType="emailAddress"
              />

              <TextInput
                label="Password"
                placeholder="Enter your password"
                value={values.password}
                onChangeText={handleChange('password')}
                onBlur={handleBlur('password')}
                error={touched.password ? errors.password : undefined}
                secureTextEntry
                textContentType="password"
              />

              <Button variant="text" onPress={() => navigation.navigate('ForgotPassword' as never)}>
                Forgot Password?
              </Button>

              <Button
                variant="primary"
                onPress={handleSubmit as any}
                loading={isSubmitting}
                style={styles.loginButton}>
                Sign In
              </Button>

              <View style={styles.registerContainer}>
                <Text variant="body">Don't have an account? </Text>
                <Button variant="text" onPress={() => navigation.navigate('Register' as never)}>
                  Sign Up
                </Button>
              </View>
            </View>
          )}
        </Formik>
      </ScrollView>
    </KeyboardAvoidingView>
  );
};

const styles = StyleSheet.create({
  container: {
    flex: 1,
  },
  scrollContent: {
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
  loginButton: {
    marginTop: 8,
  },
  registerContainer: {
    flexDirection: 'row',
    justifyContent: 'center',
    alignItems: 'center',
    marginTop: 16,
  },
});

export default LoginScreen;
