import { Link } from 'react-router';

import { DancingHeading } from '@/components/common/DancingHeading';
import { Button } from '@/components/ui/button';

interface CtaBandProps {
  /** Headline in the dancing mini-markup. */
  title: string;
  buttonLabel: string;
  to: string;
}

/** The evening-gradient call-to-action band at the bottom of the gallery and category pages. */
export function CtaBand({ title, buttonLabel, to }: CtaBandProps) {
  return (
    <section className="relative flex flex-col items-center gap-4 overflow-hidden bg-[linear-gradient(160deg,#BFD9EA,#CDB8E0)] px-5 py-14 text-center sm:px-8 sm:py-16">
      <DancingHeading as="h2" text={title} className="display-2" highlightColor="plum" />
      <Button asChild variant="dark">
        <Link to={to}>{buttonLabel}</Link>
      </Button>
    </section>
  );
}
