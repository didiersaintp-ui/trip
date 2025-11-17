/**
 * Empty State Component
 * Lottie animation for empty states
 */

import React from 'react';
import {View, StyleSheet} from 'react-native';
import LottieView from 'lottie-react-native';
import {Text} from './Text';
import {Button} from './Button';
import {useTheme} from '@components/theme/ThemeProvider';

interface EmptyStateProps {
  icon?: string;
  title: string;
  message?: string;
  actionLabel?: string;
  onAction?: () => void;
  animation?: any;
}

export const EmptyState: React.FC<EmptyStateProps> = ({
  icon,
  title,
  message,
  actionLabel,
  onAction,
  animation,
}) => {
  const {colors} = useTheme();

  return (
    <View style={styles.container}>
      {animation ? (
        <LottieView
          source={animation}
          autoPlay
          loop
          style={styles.animation}
        />
      ) : icon ? (
        <View style={styles.iconContainer}>
          <Text style={[styles.icon, {color: colors.textSecondary}]}>
            {icon}
          </Text>
        </View>
      ) : null}

      <Text variant="h3" style={styles.title}>
        {title}
      </Text>

      {message && (
        <Text variant="body" style={[styles.message, {color: colors.textSecondary}]}>
          {message}
        </Text>
      )}

      {actionLabel && onAction && (
        <Button
          variant="primary"
          onPress={onAction}
          style={styles.button}
        >
          {actionLabel}
        </Button>
      )}
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    flex: 1,
    justifyContent: 'center',
    alignItems: 'center',
    padding: 32,
  },
  animation: {
    width: 200,
    height: 200,
    marginBottom: 24,
  },
  iconContainer: {
    marginBottom: 24,
  },
  icon: {
    fontSize: 64,
  },
  title: {
    textAlign: 'center',
    marginBottom: 12,
  },
  message: {
    textAlign: 'center',
    marginBottom: 24,
  },
  button: {
    minWidth: 150,
  },
});

export const EmptySearchResults: React.FC<{onReset: () => void}> = ({onReset}) => (
  <EmptyState
    animation={require('@assets/animations/empty-search.json')}
    title="No results found"
    message="Try adjusting your search criteria"
    actionLabel="Clear Filters"
    onAction={onReset}
  />
);

export const EmptyFavorites: React.FC<{onAdd: () => void}> = ({onAdd}) => (
  <EmptyState
    animation={require('@assets/animations/empty-favorites.json')}
    title="No favorites yet"
    message="Save your frequent routes for quick access"
    actionLabel="Add Favorite"
    onAction={onAdd}
  />
);

export const EmptyBookings: React.FC<{onSearch: () => void}> = ({onSearch}) => (
  <EmptyState
    animation={require('@assets/animations/empty-bookings.json')}
    title="No bookings yet"
    message="Start planning your journey"
    actionLabel="Search Routes"
    onAction={onSearch}
  />
);
