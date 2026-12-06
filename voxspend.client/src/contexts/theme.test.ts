import { createElement, type ReactNode } from 'react';
import { renderHook } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { ThemeContext, useTheme, type ThemeContextType } from './theme';

describe('useTheme', () => {
  it('returns the provided context', () => {
    const value: ThemeContextType = { theme: 'dark', setTheme: vi.fn(), toggleTheme: vi.fn() };
    const wrapper = ({ children }: { children: ReactNode }) =>
      createElement(ThemeContext.Provider, { value }, children);

    const { result } = renderHook(() => useTheme(), { wrapper });

    expect(result.current).toBe(value);
  });

  it('throws outside a ThemeProvider', () => {
    vi.spyOn(console, 'error').mockImplementation(() => {});
    expect(() => renderHook(() => useTheme())).toThrow('useTheme must be used within a ThemeProvider');
  });
});
