export type ThemeId = 'sky' | 'purple' | 'emerald' | 'yellow' | 'red' | 'dark' | 'midnight' | 'cosmic';

export type ThemeMode = 'light' | 'dark';

export type Theme = {
  id: ThemeId;
  label: string;
  mode: ThemeMode;
  swatch: string;
};

export const THEMES: Theme[] = [
  { id: 'sky', label: 'Sky', mode: 'light', swatch: '#1769aa' },
  { id: 'purple', label: 'Purple', mode: 'light', swatch: '#6d28d9' },
  { id: 'emerald', label: 'Emerald', mode: 'light', swatch: '#047857' },
  { id: 'yellow', label: 'Yellow', mode: 'light', swatch: '#eab308' },
  { id: 'red', label: 'Red', mode: 'light', swatch: '#b91c1c' },
  { id: 'dark', label: 'Dark', mode: 'dark', swatch: '#46556b' },
  { id: 'midnight', label: 'Midnight', mode: 'dark', swatch: '#2b4a86' },
  { id: 'cosmic', label: 'Cosmic', mode: 'dark', swatch: '#8b6cff' },
];

export const DEFAULT_THEME: ThemeId = 'sky';
export const THEME_STORAGE_KEY = 'grievance-theme';
