/**
 * React Navigation types
 */

import {NavigatorScreenParams} from '@react-navigation/native';
import {StackScreenProps} from '@react-navigation/stack';
import {BottomTabScreenProps} from '@react-navigation/bottom-tabs';
import {Itinerary} from './itinerary.types';
import {Booking} from './booking.types';
import {Location} from './location.types';

// Root Stack Navigator
export type RootStackParamList = {
  Splash: undefined;
  Onboarding: undefined;
  Auth: NavigatorScreenParams<AuthStackParamList>;
  Main: NavigatorScreenParams<MainTabParamList>;
};

// Auth Stack Navigator
export type AuthStackParamList = {
  Login: undefined;
  Register: undefined;
  ForgotPassword: undefined;
};

// Main Tab Navigator
export type MainTabParamList = {
  Home: undefined;
  Search: undefined;
  Bookings: undefined;
  Profile: undefined;
};

// Home Stack Navigator
export type HomeStackParamList = {
  HomeMain: undefined;
  SearchLocation: {
    field: 'origin' | 'destination';
    onSelect: (location: Location) => void;
  };
  ItineraryResults: {
    origin: Location;
    destination: Location;
    departureTime?: string;
  };
  ItineraryDetail: {
    itinerary: Itinerary;
  };
  Booking: {
    itinerary: Itinerary;
  };
  Payment: {
    bookingId: string;
    amount: number;
  };
  BookingConfirmation: {
    booking: Booking;
  };
};

// Profile Stack Navigator
export type ProfileStackParamList = {
  ProfileMain: undefined;
  Settings: undefined;
  Favorites: undefined;
  History: undefined;
  PaymentMethods: undefined;
  EditProfile: undefined;
  Notifications: undefined;
};

// Screen Props Types
export type RootStackScreenProps<T extends keyof RootStackParamList> = StackScreenProps<
  RootStackParamList,
  T
>;

export type AuthStackScreenProps<T extends keyof AuthStackParamList> = StackScreenProps<
  AuthStackParamList,
  T
>;

export type MainTabScreenProps<T extends keyof MainTabParamList> = BottomTabScreenProps<
  MainTabParamList,
  T
>;

export type HomeStackScreenProps<T extends keyof HomeStackParamList> = StackScreenProps<
  HomeStackParamList,
  T
>;

export type ProfileStackScreenProps<T extends keyof ProfileStackParamList> = StackScreenProps<
  ProfileStackParamList,
  T
>;

// Declare global navigation types
declare global {
  namespace ReactNavigation {
    interface RootParamList extends RootStackParamList {}
  }
}
