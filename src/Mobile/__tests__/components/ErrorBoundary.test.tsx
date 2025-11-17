/**
 * ErrorBoundary Component Tests
 * Component tests for error boundary
 */

import React from 'react';
import {render, fireEvent} from '@testing-library/react-native';
import {ErrorBoundary} from '@components/ui/ErrorBoundary';
import {Text} from 'react-native';

// Component that throws an error
const ThrowError: React.FC<{shouldThrow: boolean}> = ({shouldThrow}) => {
  if (shouldThrow) {
    throw new Error('Test error');
  }
  return <Text>No error</Text>;
};

describe('ErrorBoundary', () => {
  beforeEach(() => {
    jest.spyOn(console, 'error').mockImplementation(() => {});
  });

  afterEach(() => {
    (console.error as jest.Mock).mockRestore();
  });

  it('should render children when there is no error', () => {
    const {getByText} = render(
      <ErrorBoundary>
        <ThrowError shouldThrow={false} />
      </ErrorBoundary>
    );

    expect(getByText('No error')).toBeTruthy();
  });

  it('should render error UI when child throws error', () => {
    const {getByText} = render(
      <ErrorBoundary>
        <ThrowError shouldThrow={true} />
      </ErrorBoundary>
    );

    expect(getByText('Oops! Something went wrong')).toBeTruthy();
    expect(getByText("We're sorry for the inconvenience. Please try again.")).toBeTruthy();
  });

  it('should call onError callback when error occurs', () => {
    const onError = jest.fn();

    render(
      <ErrorBoundary onError={onError}>
        <ThrowError shouldThrow={true} />
      </ErrorBoundary>
    );

    expect(onError).toHaveBeenCalled();
    expect(onError.mock.calls[0][0]).toBeInstanceOf(Error);
  });

  it('should reset error state when Try Again is pressed', () => {
    const {getByText, rerender} = render(
      <ErrorBoundary>
        <ThrowError shouldThrow={true} />
      </ErrorBoundary>
    );

    // Error UI should be displayed
    expect(getByText('Oops! Something went wrong')).toBeTruthy();

    // Press Try Again
    const tryAgainButton = getByText('Try Again');
    fireEvent.press(tryAgainButton);

    // Re-render with no error
    rerender(
      <ErrorBoundary>
        <ThrowError shouldThrow={false} />
      </ErrorBoundary>
    );

    // Children should be displayed
    expect(getByText('No error')).toBeTruthy();
  });

  it('should render custom fallback if provided', () => {
    const customFallback = <Text>Custom error message</Text>;

    const {getByText} = render(
      <ErrorBoundary fallback={customFallback}>
        <ThrowError shouldThrow={true} />
      </ErrorBoundary>
    );

    expect(getByText('Custom error message')).toBeTruthy();
  });
});
