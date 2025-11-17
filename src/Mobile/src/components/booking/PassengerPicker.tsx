/**
 * PassengerPicker Component
 */

import React from 'react';
import {View, StyleSheet, TouchableOpacity} from 'react-native';
import {Text} from '@components/ui';
import {Passenger} from '@types/booking.types';
import Icon from 'react-native-vector-icons/MaterialCommunityIcons';

interface PassengerPickerProps {
  passengers: Passenger[];
  onChange: (passengers: Passenger[]) => void;
}

export const PassengerPicker: React.FC<PassengerPickerProps> = ({passengers, onChange}) => {
  const addPassenger = (type: Passenger['type']) => {
    const newPassenger: Passenger = {
      id: Date.now().toString(),
      type,
    };
    onChange([...passengers, newPassenger]);
  };

  const removePassenger = (id: string) => {
    onChange(passengers.filter(p => p.id !== id));
  };

  const getPassengerCount = (type: Passenger['type']) => {
    return passengers.filter(p => p.type === type).length;
  };

  return (
    <View style={styles.container}>
      {(['adult', 'child', 'senior', 'student'] as const).map(type => (
        <View key={type} style={styles.row}>
          <Text variant="body" style={styles.label}>
            {type.charAt(0).toUpperCase() + type.slice(1)}
          </Text>
          <View style={styles.controls}>
            <TouchableOpacity
              style={styles.button}
              onPress={() => {
                const passenger = passengers.find(p => p.type === type);
                if (passenger) removePassenger(passenger.id);
              }}
              disabled={getPassengerCount(type) === 0}>
              <Icon name="minus" size={20} color="#666" />
            </TouchableOpacity>
            <Text variant="body" style={styles.count}>
              {getPassengerCount(type)}
            </Text>
            <TouchableOpacity style={styles.button} onPress={() => addPassenger(type)}>
              <Icon name="plus" size={20} color="#666" />
            </TouchableOpacity>
          </View>
        </View>
      ))}
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    gap: 12,
  },
  row: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  label: {
    flex: 1,
  },
  controls: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 16,
  },
  button: {
    width: 32,
    height: 32,
    borderRadius: 16,
    backgroundColor: '#F0F0F0',
    justifyContent: 'center',
    alignItems: 'center',
  },
  count: {
    minWidth: 20,
    textAlign: 'center',
  },
});
