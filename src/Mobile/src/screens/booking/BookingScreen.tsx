/**
 * Booking Screen
 * Configure booking details (passengers, options)
 */

import React from 'react';
import {View, StyleSheet, ScrollView} from 'react-native';
import {useNavigation, useRoute} from '@react-navigation/native';
import {Text, Card, Button} from '@components/ui';
import {PassengerPicker} from '@components/booking';
import {formatPrice} from '@utils/formatters';
import {HomeStackScreenProps} from '@types/navigation.types';
import {Passenger} from '@types/booking.types';

type Props = HomeStackScreenProps<'Booking'>;

const BookingScreen: React.FC = () => {
  const navigation = useNavigation();
  const route = useRoute<Props['route']>();
  const {itinerary} = route.params;

  const [passengers, setPassengers] = React.useState<Passenger[]>([
    {id: '1', type: 'adult'},
  ]);

  const totalPrice = itinerary.price.amount * passengers.length;

  const handleProceedToPayment = async () => {
    // Create booking
    const bookingId = 'mock-booking-id';
    navigation.navigate('Payment' as never, {bookingId, amount: totalPrice} as never);
  };

  return (
    <View style={styles.container}>
      <ScrollView contentContainerStyle={styles.content}>
        <Card style={styles.section}>
          <Text variant="h3" style={styles.sectionTitle}>
            Trip Summary
          </Text>
          <View style={styles.summaryRow}>
            <Text variant="body">
              {itinerary.origin.name} → {itinerary.destination.name}
            </Text>
          </View>
          <View style={styles.summaryRow}>
            <Text variant="caption">Departure</Text>
            <Text variant="body">
              {new Date(itinerary.departureTime).toLocaleString()}
            </Text>
          </View>
        </Card>

        <Card style={styles.section}>
          <Text variant="h3" style={styles.sectionTitle}>
            Passengers
          </Text>
          <PassengerPicker passengers={passengers} onChange={setPassengers} />
        </Card>

        <Card style={styles.section}>
          <View style={styles.priceRow}>
            <Text variant="body">Subtotal ({passengers.length} passenger{passengers.length > 1 ? 's' : ''})</Text>
            <Text variant="body">{formatPrice({amount: totalPrice, currency: itinerary.price.currency})}</Text>
          </View>
          <View style={styles.priceRow}>
            <Text variant="h3">Total</Text>
            <Text variant="h3">{formatPrice({amount: totalPrice, currency: itinerary.price.currency})}</Text>
          </View>
        </Card>
      </ScrollView>

      <View style={styles.footer}>
        <Button variant="primary" onPress={handleProceedToPayment} style={styles.button}>
          Proceed to Payment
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
  summaryRow: {
    marginBottom: 8,
  },
  priceRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    marginBottom: 8,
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

export default BookingScreen;
