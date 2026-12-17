---
name: new-component
description: Creates a new React component in the RacheliOstPhoto client (src/client) - picks the right folder, writes the typed component, adds its Hebrew and English strings, writes a test, and runs the checks. Use whenever the user asks to add, create, build or extract a component, button, card, badge, dialog, section, form or any other piece of UI in the site or the admin area, in any language, even if they never say "component". Not for editing an existing component, unless part of it is being extracted into a new one.
argument-hint: '[ComponentName] [what it does and where it appears]'
---

# New client component

Request: $ARGUMENTS

`src/client/CLAUDE.md` holds the conventions (data flow, styling, text, forms, tests). Read it first if it is not already in context. This skill is the order of work and the decisions along the way; it does not repeat those rules.

## 1. Check that it should be new

Search `src/client/src/components/` and the relevant `features/` folder for something close. Prefer a new prop or `variant` on an existing component when the two would look and behave the same. In particular, `Button`, `FormField`, `Skeleton`, `EmptyState`, `ErrorState`, `QueryBoundary`, `CtaBand`, `BookingStatusChip` and the catalog's `StatusBadge` cover many requests.

If an existing component already does the job, say so and use it instead.

Make reasonable choices about name and look from the request and the design reference, and state them at the end. Ask only when the answer changes what gets built, such as where the component appears.

## 2. Choose the folder

| The component is                                                      | Folder               |
| --------------------------------------------------------------------- | -------------------- |
| Used by one screen or area                                            | `features/<area>/`   |
| Used by several areas, and knows about the site (text, photos, links) | `components/common/` |
| A generic control with no site knowledge and no `t()`                 | `components/ui/`     |

Start in `features/` when unsure; moving a component up later is cheap. File names are PascalCase (`PhotoBadge.tsx`), except in `components/ui/`, which uses kebab-case (`form-field.tsx`).

A whole page is also a route: register it in `app/router.tsx`.

## 3. Look at the design

Open the matching reference in `docs/design/screens/` and take sizes, colours, corner radii and spacing from it. If the component has no reference, follow the closest existing component and mention that in the summary.

Read one or two neighbouring components in the target folder too, and match them.

## 4. Write the component

```tsx
import { useTranslation } from 'react-i18next';

import { cn } from '@/lib/cn';

interface PhotoCountBadgeProps {
  count: number;
  className?: string;
}

/** The pill on a category cover that says how many photos are inside. */
export function PhotoCountBadge({ count, className }: PhotoCountBadgeProps) {
  const { t } = useTranslation();

  return (
    <span
      className={cn(
        'inline-flex items-center rounded-full bg-butter px-3 py-1 text-[13px] font-semibold text-ink',
        className,
      )}
    >
      {t('common.photosCount', { count })}
    </span>
  );
}
```

Decisions that are easy to get wrong:

- **Props:** pass only what is rendered. Accept `className` when a parent may need to position the component. A thin wrapper around one element extends `React.ComponentProps<'span'>` and spreads the rest, as `StatusBadge` does.
- **Data:** a presentational component receives data as props. One that loads its own calls a hook from `hooks/`, and its parent wraps it in a `QueryBoundary` with a skeleton shaped like the content. If the hook is missing, build the layers below it as well (service, query key, hook).
- **Semantics:** use `<button>` (through `Button`) for actions and `<Link>` for navigation. Anything without visible text needs an `aria-label` from `t()`.
- **A control that is busy:** if disabling it would lose keyboard focus, use `aria-disabled` and ignore clicks, as `SharePhotoButton` does.

## 5. Add the text

Add each key to both `i18n/locales/he.json` and `en.json`, at the same place, under the section of the screen it belongs to (`common` when shared, `admin.<screen>` in the admin area). Reuse an existing key if it says the same thing.

Write natural Hebrew in the tone of the neighbouring strings, not a literal translation. Hebrew goes only into `he.json`: a Hebrew character in a component, comment or test fails CI.

For a counted string, English needs `_one` and `_other`; Hebrew needs `_one`, `_two`, `_many` and `_other`.

## 6. Use it

Render the component where the user asked for it, so that it is not dead code. If they did not say where and it is not obvious, leave it unplaced and say so.

## 7. Write the test

Add `<Component>.test.tsx` next to the component when it has behaviour: a condition, an interaction, a calculation or an error state. Markup that only displays its props does not need its own test. Test what the visitor sees and does, not class names.

```tsx
import { render, screen } from '@testing-library/react';
import i18next from 'i18next';
import { describe, expect, it } from 'vitest';

import '@/i18n';

import { PhotoCountBadge } from './PhotoCountBadge';

describe('PhotoCountBadge', () => {
  it('shows how many photos the category has', () => {
    render(<PhotoCountBadge count={3} />);

    expect(i18next.exists('common.photosCount', { count: 3 })).toBe(true);
    expect(screen.getByText(i18next.t('common.photosCount', { count: 3 }))).toBeInTheDocument();
  });
});
```

A missing key makes `t()` return the key itself, in the component and in the assertion alike, so the test passes without checking anything. Two things prevent that: `import '@/i18n'` loads the translations (importing from `@/test/public-app` does too), and `i18next.exists` proves that a new key is spelled correctly.

A component that uses `Link` needs a `MemoryRouter`. One that loads data is easier to test through its screen, with `renderPublicApp` and a replaced `fetch`.

## 8. Check

Format only the files you touched, from `src/client`:

```
npx prettier --write <files>
```

Then, from the repository root:

```
npm run check:hebrew
npm run lint:client
npm run build:client                    # the only step that type-checks
npm run test:client -- PhotoCountBadge  # your test
npm run test:client                     # everything, including the he/en key comparison
```

Fix what your change broke. If something unrelated already failed, report it and leave it alone.

Then go over what the tools cannot see: the layout holds in both RTL and LTR and at phone width, touch targets are at least 44 px, and keyboard focus works. If you did not look at it in a browser, say so.

## 9. Report

Reply in the user's language, briefly: the files added or changed, where the component appears, choices made on their behalf, and the result of the checks. Do not commit unless asked.
