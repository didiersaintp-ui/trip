/**
 * Itinerary Results Screen
 * Displays list of available itineraries
 */

import React from 'react';
import {View, StyleSheet, FlatList, TouchableOpacity} from 'react-native';
import {useNavigation, useRoute} from '@react-navigation/native';
import {Text, Card, Badge, Button} from '@components/ui';
import {useTheme} from '@components/theme/ThemeProvider';
import {HomeStackScreenProps} from '@types/navigation.types';
import {Itinerary} from '@types/itinerary.types';
import {formatDuration, formatPrice} from '@utils/formatters';
import Icon from 'react-native-vector-icons/MaterialCommunityIcons';

type Props = HomeStackScreenProps<'ItineraryResults'>;

const ItineraryResultsScreen: React.FC = () => {
  const navigation = useNavigation();
  const route = useRoute<Props['route']>();
  const {colors} = useTheme();
  const {origin, destination} = route.params;

  // Mock data - would come from API
  const [itineraries, setItineraries] = React.useState<Itinerary[]>([]);
  const [loading, setLoading] = React.useState(false);

  React.useEffect(() => {
    // Fetch itineraries from API
    // dispatch(searchItineraries({origin, destination}));
  }, [origin, destination]);

  const renderItinerary = ({item}: {item: Itinerary}) => (
    <TouchableOpacity
      onPress={() =>
        navigation.navigate('ItineraryDetail' as never, {itinerary: item} as never)
      }>
      <Card style={styles.itineraryCard}>
        <View style={styles.itineraryHeader}>
          <View style={styles.timeContainer}>
            <Text variant="h3">{new Date(item.departureTime).toLocaleTimeString('en-US', {hour: '2-digit', minute: '2-digit'})}</Text>
            <Icon name="arrow-right" size={20} color={colors.textSecondary} />
            <Text variant="h3">{new Date(item.arrivalTime).toLocaleTimeString('en-US', {hour: '2-digit', minute: '2-digit'})}</Text>
          </View>
          <Text variant="h3" style={{color: colors.primary}}>
            {formatPrice(item.price)}
          </Text>
        </View>

        <View style={styles.itineraryDetails}>
          <View style={styles.detailItem}>
            <Icon name="clock-outline" size={16} color={colors.textSecondary} />
            <Text variant="caption">{formatDuration(item.duration)}</Text>
          </View>
          <View style={styles.detailItem}>
            <Icon name="swap-horizontal" size={16} color={colors.textSecondary} />
            <Text variant="caption">{item.transfers} transfers</Text>
          </View>
          <View style={styles.detailItem}>
            <Icon name="walk" size={16} color={colors.textSecondary} />
            <Text variant="caption">{Math.round(item.walkingDistance)}m</Text>
          </View>
          <View style={styles.detailItem}>
            <Icon name="leaf" size={16} color={colors.success} />
            <Text variant="caption">{item.emissions}g CO2</Text>
          </View>
        </View>

        <View style={styles.modesContainer}>
          {item.legs.map((leg, index) => (
            <Badge key={index} variant="outline" text={leg.mode} />
          ))}
        </View>
      </Card>
    </TouchableOpacity>
  );

  return (
    <View style={styles.container}>
      <FlatList
        data={itineraries}
        renderItem={renderItinerary}
        keyExtractor={item => item.id}
        contentContainerStyle={styles.listContent}
        ListEmptyComponent={
          <View style={styles.emptyContainer}>
            <Icon name="map-search" size={64} color={colors.textSecondary} />
            <Text variant="body" style={styles.emptyText}>
              No itineraries found
            </Text>
            <Button variant="primary" onPress={() => navigation.goBack()}>
              Try Again
            </Button>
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
  itineraryCard: {
    padding: 16,
  },
  itineraryHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 12,
  },
  timeContainer: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  itineraryDetails: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 16,
    marginBottom: 12,
  },
  detailItem: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
  },
  modesContainer: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 8,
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

export default ItineraryResultsScreen;
