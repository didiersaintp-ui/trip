/**
 * Itinerary Detail Screen
 * Detailed view of a single itinerary
 */

import React from 'react';
import {View, StyleSheet, ScrollView} from 'react-native';
import {useNavigation, useRoute} from '@react-navigation/native';
import {Text, Card, Button} from '@components/ui';
import {MapView} from '@components/map';
import {LegItem} from '@components/itinerary';
import {useTheme} from '@components/theme/ThemeProvider';
import {HomeStackScreenProps} from '@types/navigation.types';
import {formatDuration, formatPrice} from '@utils/formatters';

type Props = HomeStackScreenProps<'ItineraryDetail'>;

const ItineraryDetailScreen: React.FC = () => {
  const navigation = useNavigation();
  const route = useRoute<Props['route']>();
  const {colors} = useTheme();
  const {itinerary} = route.params;

  return (
    <View style={styles.container}>
      <ScrollView>
        <MapView style={styles.map} itinerary={itinerary} />

        <Card style={styles.summaryCard}>
          <View style={styles.summaryRow}>
            <Text variant="h2">
              {new Date(itinerary.departureTime).toLocaleTimeString('en-US', {
                hour: '2-digit',
                minute: '2-digit',
              })}
            </Text>
            <Text variant="body" style={{opacity: 0.7}}>
              {formatDuration(itinerary.duration)}
            </Text>
            <Text variant="h2">
              {new Date(itinerary.arrivalTime).toLocaleTimeString('en-US', {
                hour: '2-digit',
                minute: '2-digit',
              })}
            </Text>
          </View>

          <View style={styles.statsRow}>
            <View style={styles.statItem}>
              <Text variant="caption">Transfers</Text>
              <Text variant="body">{itinerary.transfers}</Text>
            </View>
            <View style={styles.statItem}>
              <Text variant="caption">Distance</Text>
              <Text variant="body">{(itinerary.distance / 1000).toFixed(1)} km</Text>
            </View>
            <View style={styles.statItem}>
              <Text variant="caption">CO2</Text>
              <Text variant="body">{itinerary.emissions}g</Text>
            </View>
          </View>
        </Card>

        <View style={styles.legsContainer}>
          <Text variant="h3" style={styles.sectionTitle}>
            Journey Details
          </Text>
          {itinerary.legs.map((leg, index) => (
            <LegItem key={leg.id} leg={leg} index={index} />
          ))}
        </View>
      </ScrollView>

      <View style={styles.footer}>
        <View style={styles.priceContainer}>
          <Text variant="caption">Total Price</Text>
          <Text variant="h2" style={{color: colors.primary}}>
            {formatPrice(itinerary.price)}
          </Text>
        </View>
        <Button
          variant="primary"
          onPress={() =>
            navigation.navigate('Booking' as never, {itinerary} as never)
          }
          style={styles.bookButton}>
          Book Now
        </Button>
      </View>
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    flex: 1,
  },
  map: {
    height: 200,
  },
  summaryCard: {
    margin: 16,
    padding: 16,
  },
  summaryRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 16,
  },
  statsRow: {
    flexDirection: 'row',
    justifyContent: 'space-around',
  },
  statItem: {
    alignItems: 'center',
    gap: 4,
  },
  legsContainer: {
    padding: 16,
  },
  sectionTitle: {
    marginBottom: 16,
  },
  footer: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    padding: 16,
    borderTopWidth: 1,
    borderTopColor: '#E0E0E0',
    backgroundColor: '#FFFFFF',
  },
  priceContainer: {
    gap: 4,
  },
  bookButton: {
    flex: 1,
    marginLeft: 16,
  },
});

export default ItineraryDetailScreen;
