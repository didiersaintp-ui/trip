/**
 * Home Navigator
 * Stack navigation for home and itinerary-related screens
 */

import React from 'react';
import {createStackNavigator} from '@react-navigation/stack';
import {HomeStackParamList} from '@types/navigation.types';

// Screens
import HomeScreen from '@screens/home/HomeScreen';
import SearchLocationScreen from '@screens/search/SearchLocationScreen';
import ItineraryResultsScreen from '@screens/home/ItineraryResultsScreen';
import ItineraryDetailScreen from '@screens/home/ItineraryDetailScreen';
import BookingScreen from '@screens/booking/BookingScreen';
import PaymentScreen from '@screens/booking/PaymentScreen';
import BookingConfirmationScreen from '@screens/booking/BookingConfirmationScreen';

const Stack = createStackNavigator<HomeStackParamList>();

const HomeNavigator: React.FC = () => {
  return (
    <Stack.Navigator
      screenOptions={{
        headerShown: true,
        headerBackTitleVisible: false,
      }}>
      <Stack.Screen
        name="HomeMain"
        component={HomeScreen}
        options={{
          title: 'MaaS',
          headerShown: false,
        }}
      />
      <Stack.Screen
        name="SearchLocation"
        component={SearchLocationScreen}
        options={{
          title: 'Search Location',
          presentation: 'modal',
        }}
      />
      <Stack.Screen
        name="ItineraryResults"
        component={ItineraryResultsScreen}
        options={{
          title: 'Itineraries',
        }}
      />
      <Stack.Screen
        name="ItineraryDetail"
        component={ItineraryDetailScreen}
        options={{
          title: 'Itinerary Details',
        }}
      />
      <Stack.Screen
        name="Booking"
        component={BookingScreen}
        options={{
          title: 'Booking',
        }}
      />
      <Stack.Screen
        name="Payment"
        component={PaymentScreen}
        options={{
          title: 'Payment',
        }}
      />
      <Stack.Screen
        name="BookingConfirmation"
        component={BookingConfirmationScreen}
        options={{
          title: 'Confirmation',
          headerLeft: () => null,
          gestureEnabled: false,
        }}
      />
    </Stack.Navigator>
  );
};

export default HomeNavigator;
