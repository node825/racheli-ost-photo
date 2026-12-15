import { cn } from '@/lib/cn';

interface ToggleSwitchProps {
  checked: boolean;
  onCheckedChange: (checked: boolean) => void;
  /** The accessible name, naming the item: "Active: Outdoor". */
  label: string;
  disabled?: boolean;
  className?: string;
}

/**
 * An on/off switch for the active flags of the catalog rows and cards. A plain button with the switch
 * role, 44 px tall, sage when on and line when off; the state is announced through aria-checked.
 */
export function ToggleSwitch({
  checked,
  onCheckedChange,
  label,
  disabled = false,
  className,
}: ToggleSwitchProps) {
  return (
    <button
      type="button"
      role="switch"
      aria-checked={checked}
      aria-label={label}
      disabled={disabled}
      onClick={() => onCheckedChange(!checked)}
      className={cn(
        'inline-flex min-h-11 min-w-11 items-center justify-center rounded-full disabled:cursor-not-allowed disabled:opacity-50',
        className,
      )}
    >
      <span
        aria-hidden="true"
        className={cn(
          'relative block h-7 w-12 rounded-full transition-colors',
          checked ? 'bg-sage' : 'bg-line-strong',
        )}
      >
        <span
          className={cn(
            'absolute top-1 block size-5 rounded-full bg-surface transition-[inset-inline-start]',
            checked ? 'start-6' : 'start-1',
          )}
        />
      </span>
    </button>
  );
}
