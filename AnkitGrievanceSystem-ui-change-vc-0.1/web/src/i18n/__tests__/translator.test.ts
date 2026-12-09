import { describe, expect, it } from 'vitest';
import { translateLiteral } from '../translator';

describe('translateLiteral', () => {
  it('translates fixed English interface copy to Hindi', () => {
    expect(translateLiteral('Submit Grievance', 'hi')).toBe('शिकायत दर्ज करें');
  });

  it('translates existing Hindi-only interface copy to English', () => {
    expect(translateLiteral('माननीय मुख्यमंत्री', 'en')).toBe('Honourable Chief Minister');
  });

  it('translates API-style status values', () => {
    expect(translateLiteral('IN_PROGRESS', 'hi')).toBe('प्रगति पर');
  });

  it('translates dynamic pagination copy', () => {
    expect(translateLiteral('Page 2 of 5', 'hi')).toBe('पृष्ठ 2 / 5');
  });

  it('preserves surrounding whitespace', () => {
    expect(translateLiteral('  Status  ', 'hi')).toBe('  स्थिति  ');
  });

  it('does not alter arbitrary citizen-entered content', () => {
    expect(translateLiteral('Broken street light near house 18', 'hi')).toBe('Broken street light near house 18');
  });
});
