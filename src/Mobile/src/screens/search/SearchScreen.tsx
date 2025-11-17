/**
 * Search Screen
 * Main search interface for planning trips
 */

import React from 'react';
import {View, StyleSheet} from 'react-native';
import {Text} from '@components/ui';

const SearchScreen: React.FC = () => {
  return (
    <View style={styles.container}>
      <Text variant="h1">Search</Text>
      <Text variant="body">Plan your next journey</Text>
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    flex: 1,
    justifyContent: 'center',
    alignItems: 'center',
    padding: 24,
  },
});

export default SearchScreen;
