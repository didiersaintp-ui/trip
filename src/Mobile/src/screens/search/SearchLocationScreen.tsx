/**
 * Search Location Screen
 * Search and select a location with autocomplete
 */

import React from 'react';
import {View, StyleSheet, FlatList, TouchableOpacity} from 'react-native';
import {useNavigation, useRoute} from '@react-navigation/native';
import {Text, TextInput, Card} from '@components/ui';
import {useTheme} from '@components/theme/ThemeProvider';
import {GeocodingResult} from '@types/location.types';
import Icon from 'react-native-vector-icons/MaterialCommunityIcons';

const SearchLocationScreen: React.FC = () => {
  const navigation = useNavigation();
  const route = useRoute<any>();
  const {colors} = useTheme();
  const {field, onSelect} = route.params;

  const [searchQuery, setSearchQuery] = React.useState('');
  const [results, setResults] = React.useState<GeocodingResult[]>([]);

  React.useEffect(() => {
    if (searchQuery.length > 2) {
      // API call to geocoding service
      // searchLocations(searchQuery);
    }
  }, [searchQuery]);

  const handleSelectLocation = (result: GeocodingResult) => {
    onSelect({
      latitude: result.location.latitude,
      longitude: result.location.longitude,
      name: result.name,
      address: result.address,
    });
    navigation.goBack();
  };

  return (
    <View style={styles.container}>
      <View style={styles.searchContainer}>
        <TextInput
          placeholder={`Search ${field} location...`}
          value={searchQuery}
          onChangeText={setSearchQuery}
          autoFocus
        />
      </View>

      <FlatList
        data={results}
        keyExtractor={item => item.id}
        renderItem={({item}) => (
          <TouchableOpacity onPress={() => handleSelectLocation(item)}>
            <Card style={styles.resultCard}>
              <Icon
                name={item.type === 'stop' ? 'bus-stop' : 'map-marker'}
                size={24}
                color={colors.primary}
              />
              <View style={styles.resultText}>
                <Text variant="body">{item.name}</Text>
                <Text variant="caption" style={{opacity: 0.7}}>
                  {item.address}
                </Text>
              </View>
            </Card>
          </TouchableOpacity>
        )}
      />
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    flex: 1,
  },
  searchContainer: {
    padding: 16,
  },
  resultCard: {
    flexDirection: 'row',
    alignItems: 'center',
    padding: 16,
    marginHorizontal: 16,
    marginBottom: 8,
    gap: 12,
  },
  resultText: {
    flex: 1,
  },
});

export default SearchLocationScreen;
