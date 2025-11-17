/**
 * E2E Test: Complete Booking Flow
 * Tests the entire user journey from search to booking confirmation
 */

import {device, element, by, expect as detoxExpect, waitFor} from 'detox';

describe('Complete Booking Flow', () => {
  beforeAll(async () => {
    await device.launchApp({
      permissions: {location: 'always'},
    });
  });

  beforeEach(async () => {
    await device.reloadReactNative();
  });

  it('should complete a full booking journey', async () => {
    // 1. Start on home screen
    await detoxExpect(element(by.text('Where from?'))).toBeVisible();

    // 2. Search for itinerary
    await element(by.text('Where from?')).tap();
    await element(by.id('search-input')).typeText('Paris Gare du Nord\n');
    await waitFor(element(by.text('Paris Gare du Nord')))
      .toBeVisible()
      .withTimeout(3000);
    await element(by.text('Paris Gare du Nord')).tap();

    await element(by.text('Where to?')).tap();
    await element(by.id('search-input')).typeText('London St Pancras\n');
    await waitFor(element(by.text('London St Pancras')))
      .toBeVisible()
      .withTimeout(3000);
    await element(by.text('London St Pancras')).tap();

    await element(by.text('Search Itineraries')).tap();

    // 3. Wait for results and select first itinerary
    await waitFor(element(by.id('itinerary-card-0')))
      .toBeVisible()
      .withTimeout(5000);
    await element(by.id('itinerary-card-0')).tap();

    // 4. View itinerary details and book
    await waitFor(element(by.text('Book Now')))
      .toBeVisible()
      .withTimeout(3000);
    await element(by.text('Book Now')).tap();

    // 5. Configure booking (add passenger)
    await waitFor(element(by.text('Passengers')))
      .toBeVisible()
      .withTimeout(3000);
    await element(by.id('add-passenger-button')).tap();
    await element(by.text('Proceed to Payment')).tap();

    // 6. Enter payment details
    await waitFor(element(by.id('card-number-input')))
      .toBeVisible()
      .withTimeout(3000);
    await element(by.id('card-number-input')).typeText('4242424242424242');
    await element(by.id('expiry-date-input')).typeText('12/25');
    await element(by.id('cvv-input')).typeText('123');

    await element(by.id('pay-button')).tap();

    // 7. Verify booking confirmation
    await waitFor(element(by.text('Booking Confirmed!')))
      .toBeVisible()
      .withTimeout(10000);
    await detoxExpect(element(by.id('qr-code'))).toBeVisible();
    await detoxExpect(element(by.text('View My Bookings'))).toBeVisible();
  });

  it('should handle offline mode gracefully', async () => {
    // Disable network
    await device.setURLBlacklist(['.*']);

    // Try to search
    await element(by.text('Where from?')).tap();
    await element(by.id('search-input')).typeText('Paris\n');

    // Should show offline indicator
    await waitFor(element(by.text('You are offline')))
      .toBeVisible()
      .withTimeout(3000);

    // Re-enable network
    await device.setURLBlacklist([]);
  });

  it('should navigate using guidance mode', async () => {
    // Complete booking first (abbreviated)
    // ... (similar steps as above)

    // Start guidance
    await element(by.text('Start Navigation')).tap();

    // Verify guidance UI
    await waitFor(element(by.id('guidance-container')))
      .toBeVisible()
      .withTimeout(3000);
    await detoxExpect(element(by.text('Next Step'))).toBeVisible();
    await detoxExpect(element(by.id('eta-display'))).toBeVisible();

    // Stop guidance
    await element(by.id('stop-guidance-button')).tap();
  });

  it('should add itinerary to favorites', async () => {
    // Search for itinerary
    await element(by.text('Where from?')).tap();
    await element(by.id('search-input')).typeText('Paris\n');
    await element(by.text('Paris Gare du Nord')).tap();

    await element(by.text('Where to?')).tap();
    await element(by.id('search-input')).typeText('London\n');
    await element(by.text('London St Pancras')).tap();

    await element(by.text('Search Itineraries')).tap();

    // Select itinerary
    await waitFor(element(by.id('itinerary-card-0')))
      .toBeVisible()
      .withTimeout(5000);
    await element(by.id('itinerary-card-0')).tap();

    // Add to favorites
    await element(by.id('favorite-button')).tap();

    // Verify favorite added
    await detoxExpect(element(by.text('Added to favorites'))).toBeVisible();

    // Navigate to favorites
    await element(by.id('tab-favorites')).tap();
    await waitFor(element(by.text('Paris → London')))
      .toBeVisible()
      .withTimeout(3000);
  });

  it('should switch language', async () => {
    // Go to settings
    await element(by.id('tab-profile')).tap();
    await element(by.text('Settings')).tap();

    // Change language
    await element(by.id('language-selector')).tap();
    await element(by.text('Français')).tap();

    // Verify UI is in French
    await waitFor(element(by.text('Paramètres')))
      .toBeVisible()
      .withTimeout(3000);

    // Switch back to English
    await element(by.id('language-selector')).tap();
    await element(by.text('English')).tap();

    await waitFor(element(by.text('Settings')))
      .toBeVisible()
      .withTimeout(3000);
  });
});
