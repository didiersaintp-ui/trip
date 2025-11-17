/**
 * Theme Provider
 * Provides theme context to the app
 */

import React, {createContext, useContext, useState, useEffect} from 'react';
import {useColorScheme} from 'react-native';
import {Theme, lightTheme, darkTheme} from './theme';

interface ThemeContextType {
  theme: 'light' | 'dark' | 'auto';
  colors: Theme['colors'];
  spacing: Theme['spacing'];
  borderRadius: Theme['borderRadius'];
  typography: Theme['typography'];
  shadows: Theme['shadows'];
  setTheme: (theme: 'light' | 'dark' | 'auto') => void;
}

const ThemeContext = createContext<ThemeContextType | undefined>(undefined);

export const ThemeProvider: React.FC<{children: React.ReactNode}> = ({children}) => {
  const systemColorScheme = useColorScheme();
  const [themeMode, setThemeMode] = useState<'light' | 'dark' | 'auto'>('auto');

  const activeTheme =
    themeMode === 'auto'
      ? systemColorScheme === 'dark'
        ? darkTheme
        : lightTheme
      : themeMode === 'dark'
      ? darkTheme
      : lightTheme;

  const value: ThemeContextType = {
    theme: themeMode,
    colors: activeTheme.colors,
    spacing: activeTheme.spacing,
    borderRadius: activeTheme.borderRadius,
    typography: activeTheme.typography,
    shadows: activeTheme.shadows,
    setTheme: setThemeMode,
  };

  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>;
};

export const useTheme = (): ThemeContextType => {
  const context = useContext(ThemeContext);
  if (!context) {
    throw new Error('useTheme must be used within ThemeProvider');
  }
  return context;
};
