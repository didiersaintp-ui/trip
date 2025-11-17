/**
 * Main App Component
 */

import React from 'react';
import {SafeAreaProvider} from 'react-native-safe-area-context';
import {Provider} from 'react-redux';
import {PersistGate} from 'redux-persist/integration/react';
import {StripeProvider} from '@stripe/stripe-react-native';
import {ThemeProvider} from '@components/theme/ThemeProvider';
import {RootNavigator} from '@navigation';
import {store, persistor} from '@store';
import ENV from '@config/env';
import {ActivityIndicator, View} from 'react-native';

const App: React.FC = () => {
  return (
    <SafeAreaProvider>
      <Provider store={store}>
        <PersistGate
          loading={
            <View style={{flex: 1, justifyContent: 'center', alignItems: 'center'}}>
              <ActivityIndicator size="large" />
            </View>
          }
          persistor={persistor}>
          <ThemeProvider>
            <StripeProvider publishableKey={ENV.STRIPE_PUBLISHABLE_KEY}>
              <RootNavigator />
            </StripeProvider>
          </ThemeProvider>
        </PersistGate>
      </Provider>
    </SafeAreaProvider>
  );
};

export default App;
