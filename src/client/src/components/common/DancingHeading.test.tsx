import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import {
  DancingHeading,
  groupDancingWords,
  parseDancingText,
} from '@/components/common/DancingHeading';

describe('parseDancingText', () => {
  it('splits dancing letters, highlight words and line breaks', () => {
    expect(parseDancingText('[L]ittle [m]oments\nthat stay *big*')).toEqual([
      { type: 'letter', value: 'L' },
      { type: 'text', value: 'ittle ' },
      { type: 'letter', value: 'm' },
      { type: 'text', value: 'oments' },
      { type: 'break' },
      { type: 'text', value: 'that stay ' },
      { type: 'highlight', value: 'big' },
    ]);
  });

  it('returns plain text untouched', () => {
    expect(parseDancingText('Hello')).toEqual([{ type: 'text', value: 'Hello' }]);
  });
});

describe('groupDancingWords', () => {
  it('keeps a dancing letter in one word with the text around it', () => {
    expect(groupDancingWords(parseDancingText("I'm [R]acheli Ostrov"))).toEqual([
      { type: 'word', parts: [{ type: 'text', value: "I'm" }] },
      { type: 'space', value: ' ' },
      {
        type: 'word',
        parts: [
          { type: 'letter', value: 'R' },
          { type: 'text', value: 'acheli' },
        ],
      },
      { type: 'space', value: ' ' },
      { type: 'word', parts: [{ type: 'text', value: 'Ostrov' }] },
    ]);
  });
});

describe('DancingHeading', () => {
  it('wraps a word with a dancing letter so it cannot break inside', () => {
    render(<DancingHeading text="Let's [s]et a date" />);

    const word = screen.getByRole('heading', { level: 1 }).querySelector('span.whitespace-nowrap');
    expect(word).toHaveTextContent(/^set$/);
  });

  it('renders the heading with rotated letters in the configured colours', () => {
    render(<DancingHeading as="h2" text="[L]ittle [m]oments" letterColors={['sea', 'apricot']} />);

    const heading = screen.getByRole('heading', { level: 2 });
    expect(heading).toHaveTextContent('Little moments');

    const [first, second] = heading.querySelectorAll('span.inline-block');
    expect(first).toHaveClass('text-sea');
    expect(first).toHaveStyle({ transform: 'rotate(-9deg) translateY(-0.14em)' });
    expect(second).toHaveClass('text-apricot');
  });
});
