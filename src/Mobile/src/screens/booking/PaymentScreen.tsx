/**
 * Payment Screen
 * Handle payment for booking
 */

import React from 'react';
import {View, StyleSheet, ScrollView} from 'react-native';
import {useNavigation, useRoute} from '@react-navigation/native';
import {Text, Card, Button} from '@components/ui';
import {CardInput} from '@components/payment';
import {formatPrice} from '@utils/formatters';
import {HomeStackScreenProps} from '@types/navigation.types';

type Props = HomeStackScreenProps<'Payment'>;

const PaymentScreen: React.FC = () => {
  const navigation = useNavigation();
  const route = useRoute<Props['route']>();
  const {bookingId, amount} = route.params;
  const [processing, setProcessing] = React.useState(false);

  const handlePayment = async () => {
    setProcessing(true);
    try {
      // Process payment via Stripe
      // await processPayment(bookingId);

      // Navigate to confirmation
      navigation.navigate('BookingConfirmation' as never, {
        booking: {id: bookingId} as any,
      } as never);
    } catch (error) {
      console.error('Payment failed:', error);
    } finally {
      setProcessing(false);
    }
  };

  return (
    <View style={styles.container}>
      <ScrollView contentContainerStyle={styles.content}>
        <Card style={styles.section}>
          <Text variant="h3" style={styles.sectionTitle}>
            Payment Amount
          </Text>
          <Text variant="h1">
            {formatPrice({amount, currency: 'EUR'})}
          </Text>
        </Card>

        <Card style={styles.section}>
          <Text variant="h3" style={styles.sectionTitle}>
            Payment Method
          </Text>
          <CardInput />
        </Card>

        <View style={styles.disclaimer}>
          <Text variant="caption" style={{opacity: 0.7, textAlign: 'center'}}>
            Your payment is secure and encrypted. By proceeding, you agree to our terms and conditions.
          </Text>
        </View>
      </ScrollView>

      <View style={styles.footer}>
        <Button
          variant="primary"
          onPress={handlePayment}
          loading={processing}
          style={styles.button}>
          Pay {formatPrice({amount, currency: 'EUR'})}
        </Button>
      </View>
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    flex: 1,
  },
  content: {
    padding: 16,
    gap: 16,
  },
  section: {
    padding: 16,
  },
  sectionTitle: {
    marginBottom: 16,
  },
  disclaimer: {
    paddingHorizontal: 16,
  },
  footer: {
    padding: 16,
    borderTopWidth: 1,
    borderTopColor: '#E0E0E0',
    backgroundColor: '#FFFFFF',
  },
  button: {
    width: '100%',
  },
});

export default PaymentScreen;
