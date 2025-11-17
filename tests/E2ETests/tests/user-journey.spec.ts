import { test, expect } from '@playwright/test';
import { faker } from '@faker-js/faker';

test.describe('Complete User Journey', () => {
  test('User registration, login, search, booking, and payment flow', async ({ page }) => {
    // Test data
    const email = faker.internet.email();
    const password = 'TestPassword123!';
    const firstName = faker.person.firstName();
    const lastName = faker.person.lastName();

    // Step 1: Navigate to home page
    await test.step('Navigate to home page', async () => {
      await page.goto('/');
      await expect(page).toHaveTitle(/MaaS Platform/);
    });

    // Step 2: Register new user
    await test.step('Register new user', async () => {
      await page.click('text=Sign Up');
      await page.fill('input[name="email"]', email);
      await page.fill('input[name="password"]', password);
      await page.fill('input[name="confirmPassword"]', password);
      await page.fill('input[name="firstName"]', firstName);
      await page.fill('input[name="lastName"]', lastName);
      await page.fill('input[name="dateOfBirth"]', '1990-01-01');
      await page.click('button[type="submit"]');

      // Verify registration success
      await expect(page.locator('text=Registration successful')).toBeVisible();
    });

    // Step 3: Login
    await test.step('Login with new credentials', async () => {
      await page.fill('input[name="email"]', email);
      await page.fill('input[name="password"]', password);
      await page.click('button[type="submit"]');

      // Verify login success
      await expect(page.locator(`text=${firstName}`)).toBeVisible();
    });

    // Step 4: Search for itinerary
    await test.step('Search for itinerary', async () => {
      await page.click('text=Plan Journey');

      // Fill origin
      await page.fill('input[placeholder="From"]', 'Gare de Lyon');
      await page.click('text=Gare de Lyon, Paris');

      // Fill destination
      await page.fill('input[placeholder="To"]', 'Châtelet');
      await page.click('text=Châtelet, Paris');

      // Select date and time
      await page.fill('input[name="departureDate"]', '2024-12-31');
      await page.fill('input[name="departureTime"]', '10:00');

      // Search
      await page.click('button:has-text("Search")');

      // Verify search results
      await expect(page.locator('.itinerary-card')).toHaveCount({ min: 1 });
    });

    // Step 5: Select itinerary
    await test.step('Select an itinerary', async () => {
      // Click on the first itinerary
      await page.click('.itinerary-card:first-child');

      // Verify itinerary details are shown
      await expect(page.locator('text=Itinerary Details')).toBeVisible();
      await expect(page.locator('text=Book Now')).toBeVisible();
    });

    // Step 6: Create booking
    await test.step('Create booking', async () => {
      await page.click('button:has-text("Book Now")');

      // Fill passenger information
      await page.fill('input[name="passengers[0].firstName"]', firstName);
      await page.fill('input[name="passengers[0].lastName"]', lastName);
      await page.fill('input[name="passengers[0].dateOfBirth"]', '1990-01-01');
      await page.selectOption('select[name="passengers[0].passengerType"]', 'Adult');
      await page.fill('input[name="passengers[0].documentNumber"]', 'AB123456');

      // Select payment method
      await page.selectOption('select[name="paymentMethod"]', 'CreditCard');

      // Submit booking
      await page.click('button:has-text("Continue to Payment")');

      // Verify booking summary
      await expect(page.locator('text=Booking Summary')).toBeVisible();
      await expect(page.locator('.total-price')).toBeVisible();
    });

    // Step 7: Complete payment
    await test.step('Complete payment', async () => {
      // Fill payment details (test card)
      await page.fill('input[name="cardNumber"]', '4242424242424242');
      await page.fill('input[name="cardExpiry"]', '12/25');
      await page.fill('input[name="cardCvc"]', '123');
      await page.fill('input[name="cardholderName"]', `${firstName} ${lastName}`);

      // Submit payment
      await page.click('button:has-text("Pay Now")');

      // Wait for payment processing
      await page.waitForSelector('text=Payment Successful', { timeout: 30000 });

      // Verify booking confirmation
      await expect(page.locator('text=Booking Confirmed')).toBeVisible();
      await expect(page.locator('.booking-reference')).toBeVisible();
    });

    // Step 8: View ticket with QR code
    await test.step('View ticket with QR code', async () => {
      await page.click('text=View Ticket');

      // Verify ticket details
      await expect(page.locator('text=Your Ticket')).toBeVisible();
      await expect(page.locator('.qr-code')).toBeVisible();
      await expect(page.locator('.ticket-number')).toBeVisible();

      // Verify ticket can be downloaded
      const downloadPromise = page.waitForEvent('download');
      await page.click('button:has-text("Download Ticket")');
      const download = await downloadPromise;
      expect(download.suggestedFilename()).toMatch(/ticket.*\.pdf/);
    });

    // Step 9: View booking in profile
    await test.step('View booking in user profile', async () => {
      await page.click('text=My Bookings');

      // Verify booking is listed
      await expect(page.locator('.booking-item')).toHaveCount({ min: 1 });

      // Click on the booking to view details
      await page.click('.booking-item:first-child');

      // Verify booking details
      await expect(page.locator('text=Booking Details')).toBeVisible();
      await expect(page.locator('.booking-status')).toHaveText('Confirmed');
    });
  });

  test('Booking cancellation flow', async ({ page }) => {
    // Assumes user is logged in
    await test.step('Login', async () => {
      await page.goto('/login');
      await page.fill('input[name="email"]', 'test@example.com');
      await page.fill('input[name="password"]', 'TestPassword123!');
      await page.click('button[type="submit"]');
    });

    await test.step('Navigate to bookings', async () => {
      await page.click('text=My Bookings');
      await expect(page.locator('.booking-item')).toHaveCount({ min: 1 });
    });

    await test.step('Cancel a booking', async () => {
      await page.click('.booking-item:first-child');
      await page.click('button:has-text("Cancel Booking")');

      // Confirm cancellation
      await page.fill('textarea[name="cancellationReason"]', 'Change of plans');
      await page.click('button:has-text("Confirm Cancellation")');

      // Verify cancellation
      await expect(page.locator('text=Booking Cancelled')).toBeVisible();
      await expect(page.locator('.booking-status')).toHaveText('Cancelled');
    });

    await test.step('Verify refund information', async () => {
      await expect(page.locator('text=Refund Information')).toBeVisible();
      await expect(page.locator('.refund-amount')).toBeVisible();
    });
  });

  test('Search with filters and preferences', async ({ page }) => {
    await test.step('Navigate to search page', async () => {
      await page.goto('/');
      await page.click('text=Plan Journey');
    });

    await test.step('Search with advanced filters', async () => {
      // Basic search
      await page.fill('input[placeholder="From"]', 'Paris');
      await page.click('text=Paris, France');
      await page.fill('input[placeholder="To"]', 'Lyon');
      await page.click('text=Lyon, France');

      // Open filters
      await page.click('text=Filters');

      // Apply filters
      await page.check('input[name="wheelchairAccessible"]');
      await page.check('input[name="transportModes"][value="train"]');
      await page.selectOption('select[name="maxTransfers"]', '1');
      await page.selectOption('select[name="optimizeFor"]', 'fastest');

      // Search
      await page.click('button:has-text("Search")');

      // Verify filtered results
      await expect(page.locator('.itinerary-card')).toHaveCount({ min: 1 });

      // Verify accessibility indicator
      await expect(page.locator('.wheelchair-accessible')).toBeVisible();
    });
  });

  test('Real-time updates and notifications', async ({ page }) => {
    await test.step('Login and view active booking', async () => {
      await page.goto('/login');
      await page.fill('input[name="email"]', 'test@example.com');
      await page.fill('input[name="password"]', 'TestPassword123!');
      await page.click('button[type="submit"]');

      await page.click('text=My Bookings');
      await page.click('.booking-item.active:first-child');
    });

    await test.step('Verify real-time updates', async () => {
      // Check for real-time status
      await expect(page.locator('.realtime-status')).toBeVisible();

      // Wait for potential updates (simulated or real)
      await page.waitForTimeout(5000);

      // Verify delay notification if present
      const delayNotification = page.locator('.delay-notification');
      if (await delayNotification.isVisible()) {
        await expect(delayNotification).toContainText(/delayed|retard/i);
      }
    });

    await test.step('Check notifications panel', async () => {
      await page.click('.notifications-icon');
      await expect(page.locator('.notifications-panel')).toBeVisible();
    });
  });
});

test.describe('Error Handling', () => {
  test('Handle API unavailability gracefully', async ({ page, context }) => {
    // Block API requests to simulate downtime
    await context.route('**/api/**', route => route.abort());

    await test.step('Attempt to search', async () => {
      await page.goto('/');
      await page.fill('input[placeholder="From"]', 'Paris');
      await page.fill('input[placeholder="To"]', 'Lyon');
      await page.click('button:has-text("Search")');

      // Verify error message
      await expect(page.locator('text=Service unavailable')).toBeVisible();
      await expect(page.locator('text=Please try again later')).toBeVisible();
    });
  });

  test('Handle payment failure', async ({ page }) => {
    // Assumes user has an active booking in payment stage
    await test.step('Attempt payment with declined card', async () => {
      await page.goto('/booking/payment');

      // Use test card that will be declined
      await page.fill('input[name="cardNumber"]', '4000000000000002');
      await page.fill('input[name="cardExpiry"]', '12/25');
      await page.fill('input[name="cardCvc"]', '123');
      await page.fill('input[name="cardholderName"]', 'Test User');

      await page.click('button:has-text("Pay Now")');

      // Verify error handling
      await expect(page.locator('text=Payment failed')).toBeVisible();
      await expect(page.locator('text=Please try another payment method')).toBeVisible();

      // Verify booking is still in pending state
      await page.goto('/my-bookings');
      await expect(page.locator('.booking-status').first()).toHaveText('Pending');
    });
  });

  test('Handle network interruption with retry', async ({ page, context }) => {
    await test.step('Simulate network interruption during booking', async () => {
      await page.goto('/');

      // Start booking process
      await page.fill('input[placeholder="From"]', 'Paris');
      await page.click('text=Paris, France');
      await page.fill('input[placeholder="To"]', 'Lyon');
      await page.click('text=Lyon, France');
      await page.click('button:has-text("Search")');

      await page.click('.itinerary-card:first-child');
      await page.click('button:has-text("Book Now")');

      // Simulate network failure
      await context.setOffline(true);
      await page.fill('input[name="passengers[0].firstName"]', 'John');
      await page.click('button:has-text("Continue to Payment")');

      // Verify offline message
      await expect(page.locator('text=No internet connection')).toBeVisible();

      // Restore connection
      await context.setOffline(false);

      // Verify retry mechanism
      await page.click('button:has-text("Retry")');
      await expect(page.locator('text=Booking Summary')).toBeVisible();
    });
  });
});
