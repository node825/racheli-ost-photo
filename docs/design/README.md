# Visual specification

This folder is the approved visual design for RacheliOstPhoto. It is the source of truth for look and feel; `tokens.css` holds the same values as tokens.

Every file here is plain, self-contained HTML. Open any of them in a browser to see the design; read the markup to see exact sizes, colours, radii and spacing. Fonts load from Google Fonts.

## Contents

| Path | What it is |
| --- | --- |
| `foundations/palette.html` | Colour palette, three named gradients, usage rules |
| `foundations/typography.html` | Fredoka / Varela Round / Assistant, type scale, "dancing letters" motif |
| `foundations/vectors-and-backgrounds.html` | The six vector illustrations and four background treatments |
| `foundations/home-mobile.html` | Home page at phone width (390 px) |
| `screens/01-home.html` … `07-booking.html` | The 7 public screens, desktop width (1280 px), Hebrew RTL |
| `screens/08-admin-login.html` … `13-admin-content.html` | The 6 admin screens |
| `assets/logo-dark.png` | Racheli's signature logo for light surfaces |
| `assets/logo-light.png` | White version for the footer and admin sidebar |
| `tokens.css` | The design tokens as CSS custom properties, ready for Tailwind 4 `@theme` |

Screens link to each other, so the public flow can be clicked through from `screens/01-home.html`.

## How to use these files when implementing

1. Treat the HTML as a reference, not as code to copy. The real client is React + TypeScript + Tailwind 4 + shadcn/ui; rebuild each screen as components, taking sizes, colours and spacing from the reference.
2. Photos are placeholders: the gradient boxes mark where `<img srcset>` from the API goes. The placeholder gradient can stay as the loading state behind the image.
3. All visible text in the references is Hebrew and must come from `locales/he.json` / `locales/en.json` in the implementation; never hard-code it.
4. Rules that must survive the port: asymmetric corner radii (one corner 70–110 px), pastels only in backgrounds and vectors, one accent colour (`#C94C73`) for buttons, one or two rotated "dancing" letters per H1, no icon libraries, no stars/hearts/crosses, no auto-playing carousels, 44 px minimum touch targets, AA contrast.
5. The admin layout is a 240 px right sidebar (`#3A3236`) with white content; it stacks above the content under 1024 px.
