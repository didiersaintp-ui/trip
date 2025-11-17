/**
 * Bookings Screen
 * List of user's bookings
 */

import React from 'react';
import {View, StyleSheet, FlatList, TouchableOpacity} from 'react-native';
import {Text, Card, Badge} from '@components/ui';
import {useTheme} from '@components/theme/ThemeProvider';
import {Booking} from '@types/booking.types';
import Icon from 'react-native-vector-icons/MaterialCommunityIcons';

const BookingsScreen: React.FC = () => {
  const {colors} = useTheme();
  const [bookings, setBookings] = React.useState<Booking[]>([]);

  const renderBooking = ({item}: {item: Booking}) => (
    <TouchableOpacity>
      <Card style={styles.bookingCard}>
        <View style={styles.bookingHeader}>
          <Text variant="h3">{item.itinerary.origin.name} → {item.itinerary.destination.name}</Text>
          <Badge
            variant={item.status === 'confirmed' ? 'success' : 'default'}
            text={item.status}
          />
        </View>

        <View style={styles.bookingDetails}>
          <View style={styles.detailRow}>
            <Icon name="calendar" size={16} color={colors.textSecondary} />
            <Text variant="body">
              {new Date(item.itinerary.departureTime).toLocaleDateString()}
            </Text>
          </View>
          <View style={styles.detailRow}>
            <Icon name="clock-outline" size={16} color={colors.textSecondary} />
            <Text variant="body">
              {new Date(item.itinerary.departureTime).toLocaleTimeString()}
            </Text>
          </View>
          <View style={styles.detailRow}>
            <Icon name="ticket" size={16} color={colors.textSecondary} />
            <Text variant="body">{item.passengers.length} passenger(s)</Text>
          </View>
        </View>

        <View style={styles.bookingFooter}>
          <Text variant="caption" style={{opacity: 0.7}}>
            Ref: {item.id}
          </Text>
          <Text variant="h4" style={{color: colors.primary}}>
            {item.currency} {item.totalPrice.toFixed(2)}
          </Text>
        </View>
      </Card>
    </TouchableOpacity>
  );

  return (
    <View style={styles.container}>
      <FlatList
        data={bookings}
        renderItem={renderBooking}
        keyExtractor={item => item.id}
        contentContainerStyle={styles.listContent}
        ListEmptyComponent={
          <View style={styles.emptyContainer}>
            <Icon name="ticket-outline" size={64} color={colors.textSecondary} />
            <Text variant="body" style={styles.emptyText}>
              No bookings yet
            </Text>
          </View>
        }
      />
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    flex: 1,
  },
  listContent: {
    padding: 16,
    gap: 12,
  },
  bookingCard: {
    padding: 16,
  },
  bookingHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 12,
  },
  bookingDetails: {
    gap: 8,
    marginBottom: 12,
  },
  detailRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  bookingFooter: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    paddingTop: 12,
    borderTopWidth: 1,
    borderTopColor: '#E0E0E0',
  },
  emptyContainer: {
    flex: 1,
    justifyContent: 'center',
    alignItems: 'center',
    paddingVertical: 80,
    gap: 16,
  },
  emptyText: {
    opacity: 0.7,
  },
});

export default BookingsScreen;
