/**
 * Button Component Tests
 */

import React from 'react';
import {render, fireEvent} from '@testing-library/react-native';
import {Button} from '@components/ui/Button';
import {ThemeProvider} from '@components/theme/ThemeProvider';

const Wrapper: React.FC<{children: React.ReactNode}> = ({children}) => (
  <ThemeProvider>{children}</ThemeProvider>
);

describe('Button', () => {
  it('renders correctly', () => {
    const {getByText} = render(
      <Wrapper>
        <Button>Click me</Button>
      </Wrapper>,
    );
    expect(getByText('Click me')).toBeTruthy();
  });

  it('calls onPress when pressed', () => {
    const onPress = jest.fn();
    const {getByText} = render(
      <Wrapper>
        <Button onPress={onPress}>Click me</Button>
      </Wrapper>,
    );
    fireEvent.press(getByText('Click me'));
    expect(onPress).toHaveBeenCalled();
  });
});
