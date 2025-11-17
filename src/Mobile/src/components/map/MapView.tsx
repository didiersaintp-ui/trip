/**
 * MapView Component
 * Wrapper around react-native-maps with MaaS-specific features
 */

import React from 'react';
import {StyleSheet, ViewStyle} from 'react-native';
import RNMapView, {Marker, Polyline, PROVIDER_DEFAULT} from 'react-native-maps';
import {Location} from '@types/location.types';
import {Itinerary} from '@types/itinerary.types';
import {MAP_CONFIG} from '@config/map.config';

interface MapViewProps {
  style?: ViewStyle;
  origin?: Location | null;
  destination?: Location | null;
  itinerary?: Itinerary;
  showUserLocation?: boolean;
  followUserLocation?: boolean;
}

export const MapView: React.FC<MapViewProps> = ({
  style,
  origin,
  destination,
  itinerary,
  showUserLocation = false,
  followUserLocation = false,
}) => {
  const mapRef = React.useRef<RNMapView>(null);

  React.useEffect(() => {
    if (origin && destination && mapRef.current) {
      mapRef.current.fitToCoordinates([origin, destination], {
        edgePadding: {top: 50, right: 50, bottom: 50, left: 50},
        animated: true,
      });
    }
  }, [origin, destination]);

  return (
    <RNMapView
      ref={mapRef}
      style={[styles.map, style]}
      provider={PROVIDER_DEFAULT}
      initialRegion={MAP_CONFIG.DEFAULT_REGION}
      showsUserLocation={showUserLocation}
      followsUserLocation={followUserLocation}
      showsMyLocationButton
      showsCompass
      showsScale>
      {origin && (
        <Marker
          coordinate={origin}
          title="Origin"
          pinColor={MAP_CONFIG.MARKER_COLORS.origin}
        />
      )}

      {destination && (
        <Marker
          coordinate={destination}
          title="Destination"
          pinColor={MAP_CONFIG.MARKER_COLORS.destination}
        />
      )}

      {itinerary?.legs.map((leg, index) =>
        leg.polyline ? (
          <Polyline
            key={index}
            coordinates={decodePolyline(leg.polyline)}
            strokeColor={MAP_CONFIG.POLYLINE_COLORS[leg.mode] || '#000'}
            strokeWidth={MAP_CONFIG.POLYLINE_WIDTH}
          />
        ) : null,
      )}
    </RNMapView>
  );
};

// Simple polyline decoder (you'd use a proper library like @mapbox/polyline)
const decodePolyline = (encoded: string): Location[] => {
  // Placeholder implementation
  return [];
};

const styles = StyleSheet.create({
  map: {
    flex: 1,
  },
});
