/**
 * LegItem Component
 * Displays a single leg of an itinerary
 */

import React from 'react';
import {View, StyleSheet} from 'react-native';
import {Text, Card} from '@components/ui';
import {Leg} from '@types/itinerary.types';
import {formatDuration} from '@utils/formatters';
import Icon from 'react-native-vector-icons/MaterialCommunityIcons';
import {useTheme} from '@components/theme/ThemeProvider';

interface LegItemProps {
  leg: Leg;
  index: number;
}

export const LegItem: React.FC<LegItemProps> = ({leg, index}) => {
  const {colors} = useTheme();

  const getModeIcon = (mode: string) => {
    const icons: Record<string, string> = {
      walk: 'walk',
      bike: 'bike',
      scooter: 'scooter',
      bus: 'bus',
      metro: 'subway',
      tram: 'tram',
      train: 'train',
      car: 'car',
      taxi: 'taxi',
      rideshare: 'car-multiple',
    };
    return icons[mode] || 'help-circle';
  };

  return (
    <Card style={styles.container}>
      <View style={styles.header}>
        <View style={styles.iconContainer}>
          <Icon name={getModeIcon(leg.mode)} size={24} color={colors.primary} />
        </View>
        <View style={styles.headerText}>
          <Text variant="h4">{leg.mode.toUpperCase()}</Text>
          {leg.route && (
            <Text variant="caption" style={{opacity: 0.7}}>
              {leg.route.shortName} - {leg.route.longName}
            </Text>
          )}
        </View>
        <Text variant="caption">{formatDuration(leg.duration)}</Text>
      </View>

      <View style={styles.details}>
        <View style={styles.stopInfo}>
          <Icon name="map-marker" size={16} color={colors.success} />
          <View style={styles.stopText}>
            <Text variant="caption" style={{opacity: 0.7}}>
              {new Date(leg.departureTime).toLocaleTimeString('en-US', {
                hour: '2-digit',
                minute: '2-digit',
              })}
            </Text>
            <Text variant="body">{leg.from.name}</Text>
          </View>
        </View>

        <View style={[styles.line, {borderLeftColor: colors.border}]} />

        <View style={styles.stopInfo}>
          <Icon name="map-marker" size={16} color={colors.error} />
          <View style={styles.stopText}>
            <Text variant="caption" style={{opacity: 0.7}}>
              {new Date(leg.arrivalTime).toLocaleTimeString('en-US', {
                hour: '2-digit',
                minute: '2-digit',
              })}
            </Text>
            <Text variant="body">{leg.to.name}</Text>
          </View>
        </View>
      </View>
    </Card>
  );
};

const styles = StyleSheet.create({
  container: {
    marginBottom: 12,
  },
  header: {
    flexDirection: 'row',
    alignItems: 'center',
    marginBottom: 12,
  },
  iconContainer: {
    width: 40,
    height: 40,
    borderRadius: 20,
    backgroundColor: '#F0F0F0',
    justifyContent: 'center',
    alignItems: 'center',
    marginRight: 12,
  },
  headerText: {
    flex: 1,
  },
  details: {
    paddingLeft: 12,
  },
  stopInfo: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    gap: 8,
  },
  stopText: {
    flex: 1,
  },
  line: {
    borderLeftWidth: 2,
    marginLeft: 8,
    height: 24,
    marginVertical: 4,
  },
});
