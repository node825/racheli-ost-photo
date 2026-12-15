import { useId } from 'react';

// Organic page backgrounds from the reference screens: light spots, hill bands and round confetti.
// One layer under the content, never behind a photo. Gradient ids are unique per instance.

const layerClassName = 'pointer-events-none absolute inset-0 h-full w-full';

interface SpotProps {
  id: string;
  color: string;
  opacity: number;
}

function RadialSpot({ id, color, opacity }: SpotProps) {
  return (
    <radialGradient id={id} cx="50%" cy="50%" r="50%">
      <stop offset="0" stopColor={color} stopOpacity={opacity} />
      <stop offset="1" stopColor={color} stopOpacity="0" />
    </radialGradient>
  );
}

/** Home hero: three light spots and a sage hill. */
export function HeroBackground() {
  const id = useId();

  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 1280 620"
      preserveAspectRatio="xMidYMid slice"
      className={layerClassName}
    >
      <defs>
        <RadialSpot id={`${id}-a`} color="#F4B8C1" opacity={0.7} />
        <RadialSpot id={`${id}-b`} color="#F6DC8C" opacity={0.6} />
        <RadialSpot id={`${id}-c`} color="#BFD9EA" opacity={0.6} />
      </defs>
      <circle cx="1000" cy="120" r="380" fill={`url(#${id}-a)`} />
      <circle cx="260" cy="560" r="360" fill={`url(#${id}-b)`} />
      <circle cx="700" cy="640" r="300" fill={`url(#${id}-c)`} />
      <path
        d="M-20 560 C 200 520, 400 600, 640 560 S 1100 520, 1300 580 L 1300 640 L -20 640 Z"
        fill="#A8C3A0"
        opacity="0.35"
      />
    </svg>
  );
}

/** Home "about" band: two evening hills. */
export function AboutBandBackground() {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 1280 400"
      preserveAspectRatio="none"
      className={layerClassName}
    >
      <path
        d="M0 40 C 200 0, 400 80, 640 40 S 1080 0, 1280 50 L 1280 400 L 0 400 Z"
        fill="#CDB8E0"
        opacity="0.35"
      />
      <path
        d="M0 120 C 240 80, 480 160, 720 120 S 1120 90, 1280 130 L 1280 400 L 0 400 Z"
        fill="#BFD9EA"
        opacity="0.45"
      />
    </svg>
  );
}

/** Gallery page header: butter and lilac spots. */
export function GalleryBackground() {
  const id = useId();

  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 1280 300"
      preserveAspectRatio="none"
      className={layerClassName}
    >
      <defs>
        <RadialSpot id={`${id}-a`} color="#F6DC8C" opacity={0.7} />
        <RadialSpot id={`${id}-b`} color="#CDB8E0" opacity={0.6} />
      </defs>
      <circle cx="1100" cy="60" r="260" fill={`url(#${id}-a)`} />
      <circle cx="200" cy="280" r="240" fill={`url(#${id}-b)`} />
    </svg>
  );
}

/** Category page header: two field hills. */
export function CategoryBackground() {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 1280 260"
      preserveAspectRatio="none"
      className={layerClassName}
    >
      <path
        d="M0 200 C 220 150, 420 240, 640 190 S 1060 150, 1280 200 L 1280 260 L 0 260 Z"
        fill="#A8C3A0"
        opacity="0.4"
      />
      <path
        d="M0 230 C 260 190, 500 260, 760 220 S 1120 190, 1280 230 L 1280 260 L 0 260 Z"
        fill="#7A9B6E"
        opacity="0.35"
      />
    </svg>
  );
}

/** Packages page: the field gradient with round confetti along the top. */
export function PackagesBackground() {
  const id = useId();

  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 1280 760"
      preserveAspectRatio="none"
      className={layerClassName}
    >
      <defs>
        <linearGradient id={`${id}-field`} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stopColor="#FBF7F2" />
          <stop offset="1" stopColor="#A8C3A0" />
        </linearGradient>
        <pattern id={`${id}-dots`} width="40" height="40" patternUnits="userSpaceOnUse">
          <circle cx="10" cy="10" r="4" fill="#F6DC8C" opacity="0.7" />
          <circle cx="30" cy="30" r="2.5" fill="#F4B8C1" opacity="0.7" />
        </pattern>
      </defs>
      <rect width="1280" height="760" fill={`url(#${id}-field)`} />
      <rect width="1280" height="300" fill={`url(#${id}-dots)`} />
    </svg>
  );
}

/** About page: a peach spot behind the portrait and a lilac hill at the bottom. */
export function AboutBackground() {
  const id = useId();

  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 1280 700"
      preserveAspectRatio="none"
      className={layerClassName}
    >
      <defs>
        <RadialSpot id={`${id}-a`} color="#F7C5A2" opacity={0.7} />
      </defs>
      <circle cx="240" cy="300" r="380" fill={`url(#${id}-a)`} />
      <path
        d="M0 620 C 240 580, 480 660, 720 620 S 1120 580, 1280 630 L 1280 700 L 0 700 Z"
        fill="#CDB8E0"
        opacity="0.4"
      />
    </svg>
  );
}

/** FAQ page header: round confetti. */
export function FaqBackground() {
  const id = useId();

  return (
    <svg aria-hidden="true" viewBox="0 0 1280 260" className={layerClassName}>
      <defs>
        <pattern id={`${id}-dots`} width="40" height="40" patternUnits="userSpaceOnUse">
          <circle cx="10" cy="10" r="4" fill="#F6DC8C" opacity="0.8" />
          <circle cx="30" cy="30" r="2.5" fill="#F4B8C1" opacity="0.8" />
        </pattern>
      </defs>
      <rect width="1280" height="260" fill={`url(#${id}-dots)`} />
    </svg>
  );
}

/** Booking page: blossom and sky spots. */
export function BookingBackground() {
  const id = useId();

  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 1280 900"
      preserveAspectRatio="none"
      className={layerClassName}
    >
      <defs>
        <RadialSpot id={`${id}-a`} color="#F4B8C1" opacity={0.7} />
        <RadialSpot id={`${id}-b`} color="#BFD9EA" opacity={0.7} />
      </defs>
      <circle cx="1120" cy="200" r="360" fill={`url(#${id}-a)`} />
      <circle cx="160" cy="760" r="340" fill={`url(#${id}-b)`} />
    </svg>
  );
}

/** Admin login: lilac and butter spots with a sage wave along the bottom, behind the sign-in card. */
export function LoginBackground() {
  const id = useId();

  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 1280 800"
      preserveAspectRatio="xMidYMid slice"
      className={layerClassName}
    >
      <defs>
        <RadialSpot id={`${id}-a`} color="#CDB8E0" opacity={0.7} />
        <RadialSpot id={`${id}-b`} color="#F6DC8C" opacity={0.7} />
      </defs>
      <circle cx="1100" cy="140" r="380" fill={`url(#${id}-a)`} />
      <circle cx="180" cy="700" r="360" fill={`url(#${id}-b)`} />
      <path
        d="M0 640 C 260 600, 520 680, 780 640 S 1180 600, 1280 650 L 1280 800 L 0 800 Z"
        fill="#A8C3A0"
        opacity="0.35"
      />
    </svg>
  );
}
