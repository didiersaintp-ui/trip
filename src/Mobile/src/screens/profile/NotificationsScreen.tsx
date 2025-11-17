import React from 'react';
import {View, StyleSheet} from 'react-native';
import {Text} from '@components/ui';

const NotificationsScreen: React.FC = () => {
  return (
    <View style={styles.container}>
      <Text variant="h3">Notifications</Text>
    </View>
  );
};

const styles = StyleSheet.create({
  container: {flex: 1, padding: 16},
});

export default NotificationsScreen;
