import { useId, type ReactNode } from 'react';

import { cn } from '@/lib/cn';

interface DashboardCardProps {
  title: string;
  children: ReactNode;
  className?: string;
}

/** The bordered 22 px card of the dashboard side column, named by its Fredoka 24 px heading. */
export function DashboardCard({ title, children, className }: DashboardCardProps) {
  const headingId = useId();

  return (
    <section
      aria-labelledby={headingId}
      className={cn(
        'flex flex-col gap-3 rounded-[22px] border border-line px-[22px] py-5',
        className,
      )}
    >
      <h2 id={headingId} className="m-0 font-display text-[24px] leading-tight font-medium">
        {title}
      </h2>
      {children}
    </section>
  );
}
