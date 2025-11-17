/**
 * Profile Navigator
 * Stack navigation for profile and settings screens
 */

import React from 'react';
import {createStackNavigator} from '@react-navigation/stack';
import {ProfileStackParamList} from '@types/navigation.types';

// Screens
import ProfileScreen from '@screens/profile/ProfileScreen';
import SettingsScreen from '@screens/profile/SettingsScreen';
import FavoritesScreen from '@screens/profile/FavoritesScreen';
import HistoryScreen from '@screens/profile/HistoryScreen';
import PaymentMethodsScreen from '@screens/profile/PaymentMethodsScreen';
import EditProfileScreen from '@screens/profile/EditProfileScreen';
import NotificationsScreen from '@screens/profile/NotificationsScreen';

const Stack = createStackNavigator<ProfileStackParamList>();

const ProfileNavigator: React.FC = () => {
  return (
    <Stack.Navigator
      screenOptions={{
        headerShown: true,
        headerBackTitleVisible: false,
      }}>
      <Stack.Screen
        name="ProfileMain"
        component={ProfileScreen}
        options={{
          title: 'Profile',
          headerShown: false,
        }}
      />
      <Stack.Screen
        name="Settings"
        component={SettingsScreen}
        options={{
          title: 'Settings',
        }}
      />
      <Stack.Screen
        name="Favorites"
        component={FavoritesScreen}
        options={{
          title: 'Favorite Places',
        }}
      />
      <Stack.Screen
        name="History"
        component={HistoryScreen}
        options={{
          title: 'Trip History',
        }}
      />
      <Stack.Screen
        name="PaymentMethods"
        component={PaymentMethodsScreen}
        options={{
          title: 'Payment Methods',
        }}
      />
      <Stack.Screen
        name="EditProfile"
        component={EditProfileScreen}
        options={{
          title: 'Edit Profile',
        }}
      />
      <Stack.Screen
        name="Notifications"
        component={NotificationsScreen}
        options={{
          title: 'Notifications',
        }}
      />
    </Stack.Navigator>
  );
};

export default ProfileNavigator;
