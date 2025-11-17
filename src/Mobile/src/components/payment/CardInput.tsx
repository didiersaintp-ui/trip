/**
 * CardInput Component
 * Credit card input using Stripe
 */

import React from 'react';
import {View, StyleSheet} from 'react-native';
import {CardField} from '@stripe/stripe-react-native';
import {useTheme} from '@components/theme/ThemeProvider';

interface CardInputProps {
  onCardChange?: (valid: boolean) => void;
}

export const CardInput: React.FC<CardInputProps> = ({onCardChange}) => {
  const {colors} = useTheme();

  return (
    <View style={styles.container}>
      <CardField
        postalCodeEnabled={false}
        placeholders={{
          number: '4242 4242 4242 4242',
        }}
        cardStyle={{
          backgroundColor: colors.surface,
          textColor: colors.text,
        }}
        style={styles.cardField}
        onCardChange={cardDetails => {
          if (onCardChange) {
            onCardChange(cardDetails.complete);
          }
        }}
      />
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    marginVertical: 8,
  },
  cardField: {
    width: '100%',
    height: 50,
  },
});
