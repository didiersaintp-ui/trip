/**
 * Profile Screen
 */

import React from 'react';
import {View, StyleSheet, ScrollView, TouchableOpacity} from 'react-native';
import {useNavigation} from '@react-navigation/native';
import {Text, Card, Button} from '@components/ui';
import {useAppSelector, useAppDispatch} from '@store/hooks';
import {logout} from '@store/slices/authSlice';
import Icon from 'react-native-vector-icons/MaterialCommunityIcons';

const ProfileScreen: React.FC = () => {
  const navigation = useNavigation();
  const dispatch = useAppDispatch();
  const user = useAppSelector(state => state.auth.user);

  const menuItems = [
    {icon: 'account-edit', label: 'Edit Profile', screen: 'EditProfile'},
    {icon: 'cog', label: 'Settings', screen: 'Settings'},
    {icon: 'heart', label: 'Favorites', screen: 'Favorites'},
    {icon: 'history', label: 'Trip History', screen: 'History'},
    {icon: 'credit-card', label: 'Payment Methods', screen: 'PaymentMethods'},
    {icon: 'bell', label: 'Notifications', screen: 'Notifications'},
  ];

  const handleLogout = () => {
    dispatch(logout());
  };

  return (
    <ScrollView style={styles.container}>
      <Card style={styles.profileCard}>
        <View style={styles.avatar}>
          <Icon name="account-circle" size={80} color="#0066FF" />
        </View>
        <Text variant="h2">{user?.firstName} {user?.lastName}</Text>
        <Text variant="body" style={{opacity: 0.7}}>{user?.email}</Text>
      </Card>

      <View style={styles.menu}>
        {menuItems.map((item, index) => (
          <TouchableOpacity
            key={index}
            style={styles.menuItem}
            onPress={() => navigation.navigate(item.screen as never)}>
            <Icon name={item.icon} size={24} color="#666" />
            <Text variant="body" style={styles.menuLabel}>{item.label}</Text>
            <Icon name="chevron-right" size={24} color="#CCC" />
          </TouchableOpacity>
        ))}
      </View>

      <View style={styles.footer}>
        <Button variant="outline" onPress={handleLogout}>
          Logout
        </Button>
      </View>
    </ScrollView>
  );
};

const styles = StyleSheet.create({
  container: {
    flex: 1,
  },
  profileCard: {
    margin: 16,
    padding: 24,
    alignItems: 'center',
  },
  avatar: {
    marginBottom: 16,
  },
  menu: {
    margin: 16,
    backgroundColor: '#FFFFFF',
    borderRadius: 12,
    overflow: 'hidden',
  },
  menuItem: {
    flexDirection: 'row',
    alignItems: 'center',
    padding: 16,
    borderBottomWidth: 1,
    borderBottomColor: '#F0F0F0',
  },
  menuLabel: {
    flex: 1,
    marginLeft: 12,
  },
  footer: {
    padding: 16,
  },
});

export default ProfileScreen;
