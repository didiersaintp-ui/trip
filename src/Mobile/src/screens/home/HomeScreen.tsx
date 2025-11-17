/**
 * Home Screen
 * Main screen with map and search functionality
 */

import React from 'react';
import {View, StyleSheet, TouchableOpacity} from 'react-native';
import {useNavigation} from '@react-navigation/native';
import {Text, Card} from '@components/ui';
import {MapView} from '@components/map';
import {useTheme} from '@components/theme/ThemeProvider';
import {Location} from '@types/location.types';
import Icon from 'react-native-vector-icons/MaterialCommunityIcons';

const HomeScreen: React.FC = () => {
  const navigation = useNavigation();
  const {colors} = useTheme();
  const [origin, setOrigin] = React.useState<Location | null>(null);
  const [destination, setDestination] = React.useState<Location | null>(null);

  const handleSearchItineraries = () => {
    if (origin && destination) {
      navigation.navigate('ItineraryResults' as never, {origin, destination} as never);
    }
  };

  return (
    <View style={styles.container}>
      <MapView
        style={styles.map}
        origin={origin}
        destination={destination}
        showUserLocation
        followUserLocation
      />

      <View style={styles.searchContainer}>
        <Card style={styles.searchCard}>
          <TouchableOpacity
            style={styles.searchInput}
            onPress={() =>
              navigation.navigate('SearchLocation' as never, {
                field: 'origin',
                onSelect: setOrigin,
              } as never)
            }>
            <Icon name="map-marker" size={24} color={colors.primary} />
            <Text variant="body" style={styles.searchText}>
              {origin?.name || 'Where from?'}
            </Text>
          </TouchableOpacity>

          <View style={styles.divider} />

          <TouchableOpacity
            style={styles.searchInput}
            onPress={() =>
              navigation.navigate('SearchLocation' as never, {
                field: 'destination',
                onSelect: setDestination,
              } as never)
            }>
            <Icon name="map-marker-outline" size={24} color={colors.primary} />
            <Text variant="body" style={styles.searchText}>
              {destination?.name || 'Where to?'}
            </Text>
          </TouchableOpacity>

          {origin && destination && (
            <TouchableOpacity style={styles.searchButton} onPress={handleSearchItineraries}>
              <Text variant="button" style={{color: colors.primary}}>
                Search Itineraries
              </Text>
              <Icon name="arrow-right" size={24} color={colors.primary} />
            </TouchableOpacity>
          )}
        </Card>
      </View>
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    flex: 1,
  },
  map: {
    flex: 1,
  },
  searchContainer: {
    position: 'absolute',
    top: 16,
    left: 16,
    right: 16,
  },
  searchCard: {
    padding: 16,
  },
  searchInput: {
    flexDirection: 'row',
    alignItems: 'center',
    paddingVertical: 12,
    gap: 12,
  },
  searchText: {
    flex: 1,
  },
  divider: {
    height: 1,
    backgroundColor: '#E0E0E0',
    marginVertical: 4,
  },
  searchButton: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    paddingVertical: 12,
    marginTop: 8,
    gap: 8,
  },
});

export default HomeScreen;
