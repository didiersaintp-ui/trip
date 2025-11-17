import React from 'react';
import {View, StyleSheet, ScrollView} from 'react-native';
import {Text, Card} from '@components/ui';

const SettingsScreen: React.FC = () => {
  return (
    <ScrollView style={styles.container}>
      <Card style={styles.section}>
        <Text variant="h3">Settings</Text>
        <Text variant="body">Manage your app preferences</Text>
      </Card>
    </ScrollView>
  );
};

const styles = StyleSheet.create({
  container: {flex: 1},
  section: {margin: 16, padding: 16},
});

export default SettingsScreen;
