/**
 * Booking Confirmation Screen
 * Shows booking success and ticket details
 */

import React from 'react';
import {View, StyleSheet, ScrollView} from 'react-native';
import {useNavigation, useRoute} from '@react-navigation/native';
import {Text, Card, Button} from '@components/ui';
import {QRCodeDisplay} from '@components/booking';
import {HomeStackScreenProps} from '@types/navigation.types';
import Icon from 'react-native-vector-icons/MaterialCommunityIcons';

type Props = HomeStackScreenProps<'BookingConfirmation'>;

const BookingConfirmationScreen: React.FC = () => {
  const navigation = useNavigation();
  const route = useRoute<Props['route']>();
  const {booking} = route.params;

  return (
    <View style={styles.container}>
      <ScrollView contentContainerStyle={styles.content}>
        <View style={styles.successHeader}>
          <View style={styles.iconContainer}>
            <Icon name="check-circle" size={64} color="#4CAF50" />
          </View>
          <Text variant="h1" style={styles.title}>
            Booking Confirmed!
          </Text>
          <Text variant="body" style={styles.subtitle}>
            Your tickets have been sent to your email
          </Text>
        </View>

        <Card style={styles.section}>
          <Text variant="h3" style={styles.sectionTitle}>
            Booking Reference
          </Text>
          <Text variant="h2">{booking.id}</Text>
        </Card>

        <Card style={styles.qrSection}>
          <Text variant="h3" style={styles.sectionTitle}>
            Your Ticket
          </Text>
          <QRCodeDisplay value={booking.id} />
          <Text variant="caption" style={styles.qrHint}>
            Show this QR code at boarding
          </Text>
        </Card>
      </ScrollView>

      <View style={styles.footer}>
        <Button variant="primary" onPress={() => navigation.navigate('Bookings' as never)}>
          View My Bookings
        </Button>
        <Button variant="outline" onPress={() => navigation.navigate('Home' as never)}>
          Back to Home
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
  successHeader: {
    alignItems: 'center',
    paddingVertical: 24,
  },
  iconContainer: {
    marginBottom: 16,
  },
  title: {
    marginBottom: 8,
    textAlign: 'center',
  },
  subtitle: {
    opacity: 0.7,
    textAlign: 'center',
  },
  section: {
    padding: 16,
  },
  qrSection: {
    padding: 16,
    alignItems: 'center',
  },
  sectionTitle: {
    marginBottom: 16,
  },
  qrHint: {
    marginTop: 16,
    opacity: 0.7,
  },
  footer: {
    padding: 16,
    gap: 8,
    borderTopWidth: 1,
    borderTopColor: '#E0E0E0',
    backgroundColor: '#FFFFFF',
  },
});

export default BookingConfirmationScreen;
