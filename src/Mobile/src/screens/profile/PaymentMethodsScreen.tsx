import React from 'react';
import {View, StyleSheet} from 'react-native';
import {Text} from '@components/ui';

const PaymentMethodsScreen: React.FC = () => {
  return (
    <View style={styles.container}>
      <Text variant="h3">Payment Methods</Text>
    </View>
  );
};

const styles = StyleSheet.create({
  container: {flex: 1, padding: 16},
});

export default PaymentMethodsScreen;
