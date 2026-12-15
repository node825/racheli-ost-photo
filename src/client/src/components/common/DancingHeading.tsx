import type * as React from 'react';

import { cn } from '@/lib/cn';

export type DeepAccent = 'accent' | 'plum' | 'sea' | 'apricot';

export type DancingToken =
  | { type: 'text'; value: string }
  | { type: 'letter'; value: string }
  | { type: 'highlight'; value: string }
  | { type: 'break' };

/**
 * Headline mini-markup used in the locale files, so translators control which letters dance:
 * `[x]` marks a dancing letter (rotated, raised, one deep accent), `*word*` a light highlight word,
 * and a line break is a newline.
 */
export function parseDancingText(text: string): DancingToken[] {
  const tokens: DancingToken[] = [];
  const pattern = /\[([^\]]+)\]|\*([^*]+)\*|\n/g;
  let lastIndex = 0;

  for (const match of text.matchAll(pattern)) {
    if (match.index > lastIndex) {
      tokens.push({ type: 'text', value: text.slice(lastIndex, match.index) });
    }

    if (match[1] !== undefined) {
      tokens.push({ type: 'letter', value: match[1] });
    } else if (match[2] !== undefined) {
      tokens.push({ type: 'highlight', value: match[2] });
    } else {
      tokens.push({ type: 'break' });
    }

    lastIndex = match.index + match[0].length;
  }

  if (lastIndex < text.length) {
    tokens.push({ type: 'text', value: text.slice(lastIndex) });
  }

  return tokens;
}

type WordPart = Exclude<DancingToken, { type: 'break' }>;

export type DancingSegment =
  { type: 'word'; parts: WordPart[] } | { type: 'space'; value: string } | { type: 'break' };

/**
 * Groups tokens into words, so a dancing letter stays glued to the rest of its word. The letter is an
 * inline-block, which the browser treats as a wrap opportunity; without the grouping "[R]acheli" could
 * wrap as "R" on one line and "acheli" on the next.
 */
export function groupDancingWords(tokens: DancingToken[]): DancingSegment[] {
  const segments: DancingSegment[] = [];
  let parts: WordPart[] = [];

  const flush = () => {
    if (parts.length > 0) {
      segments.push({ type: 'word', parts });
      parts = [];
    }
  };

  for (const token of tokens) {
    if (token.type === 'break') {
      flush();
      segments.push(token);
    } else if (token.type === 'text') {
      for (const piece of token.value.split(/(\s+)/)) {
        if (piece === '') continue;

        if (/^\s+$/.test(piece)) {
          flush();
          segments.push({ type: 'space', value: piece });
        } else {
          parts.push({ type: 'text', value: piece });
        }
      }
    } else {
      parts.push(token);
    }
  }

  flush();
  return segments;
}

export type HighlightColor = DeepAccent | 'ink';

const colorClassName: Record<HighlightColor, string> = {
  accent: 'text-accent',
  plum: 'text-plum',
  sea: 'text-sea',
  apricot: 'text-apricot',
  ink: 'text-ink',
};

// Rotation and lift per dancing letter, alternating; em units scale with the headline size (72 px desktop, 44 px mobile).
const dances = [
  { rotate: -9, lift: -0.14 },
  { rotate: 7, lift: 0.08 },
] as const;

interface DancingHeadingProps extends Omit<React.ComponentProps<'h1'>, 'children'> {
  as?: 'h1' | 'h2' | 'h3' | 'p' | 'div';
  text: string;
  /** Colour per dancing letter, in order. Defaults to raspberry then plum, as in the reference screens. */
  letterColors?: readonly DeepAccent[];
  highlightColor?: HighlightColor;
}

export function DancingHeading({
  as: Tag = 'h1',
  text,
  letterColors = ['accent', 'plum'],
  highlightColor = 'plum',
  className,
  ...props
}: DancingHeadingProps) {
  let letterIndex = 0;

  const renderPart = (part: WordPart, key: number) => {
    switch (part.type) {
      case 'highlight':
        return (
          <span key={key} className={cn('font-light', colorClassName[highlightColor])}>
            {part.value}
          </span>
        );
      case 'letter': {
        const color = letterColors[letterIndex % letterColors.length] ?? 'accent';
        const dance = dances[letterIndex % dances.length] ?? dances[0];
        letterIndex += 1;

        return (
          <span
            key={key}
            className={cn('inline-block', colorClassName[color])}
            style={{ transform: `rotate(${dance.rotate}deg) translateY(${dance.lift}em)` }}
          >
            {part.value}
          </span>
        );
      }
      default:
        return <span key={key}>{part.value}</span>;
    }
  };

  return (
    <Tag className={cn('m-0', className)} {...props}>
      {groupDancingWords(parseDancingText(text)).map((segment, index) => {
        switch (segment.type) {
          case 'break':
            return <br key={index} />;
          case 'space':
            return segment.value;
          default: {
            const [only] = segment.parts;
            if (segment.parts.length === 1 && only) {
              return renderPart(only, index);
            }

            return (
              <span key={index} className="whitespace-nowrap">
                {segment.parts.map((part, partIndex) => renderPart(part, partIndex))}
              </span>
            );
          }
        }
      })}
    </Tag>
  );
}
