import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import i18next from 'i18next';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import {
  findTimeout,
  jsonResponse,
  OUTDOOR_PACKAGE_ID,
  publicFixtures,
  renderPublicApp,
} from '@/test/public-app';

// The booking screen through the real routes, hooks, schema and HTTP client at /he/booking, with `fetch`
// answering from fixtures. Text is asserted through i18next, never as literals.

const t = i18next.getFixedT('he');
let bookingAnswer: () => Response = () => jsonResponse({ referenceCode: 'RO-1001' }, 201);

function answer(url: URL, init?: RequestInit): Response {
  if (url.pathname === '/api/v1/booking-requests' && init?.method === 'POST') {
    return bookingAnswer();
  }

  switch (url.pathname) {
    case '/api/v1/site-settings':
      return jsonResponse(publicFixtures.settings);
    case '/api/v1/packages':
      return jsonResponse(publicFixtures.packages);
    default:
      return jsonResponse({ status: 404, errorCode: 'resource.not_found', traceId: 't' }, 404);
  }
}

const fetchMock = vi.fn((input: RequestInfo | URL, init?: RequestInit) =>
  Promise.resolve(answer(new URL(String(input)), init)),
);

function bookingPosts(): Record<string, unknown>[] {
  return fetchMock.mock.calls
    .filter(
      ([input, init]) =>
        String(input).includes('/api/v1/booking-requests') && init?.method === 'POST',
    )
    .map(([, init]) => JSON.parse(String(init?.body)) as Record<string, unknown>);
}

const field = (name: string) => screen.getByLabelText(t(`booking.fields.${name}`));
const findSubmit = () => screen.findByRole('button', { name: t('booking.submit') }, findTimeout);

async function fillValidForm(user: ReturnType<typeof userEvent.setup>) {
  await user.type(field('fullName'), 'Test Parent');
  await user.type(field('phone'), '053-1234567');
  await user.type(field('email'), 'parent@example.com');
  await user.selectOptions(field('package'), OUTDOOR_PACKAGE_ID);
}

describe('BookingPage', () => {
  const user = userEvent.setup();

  beforeEach(() => {
    fetchMock.mockClear();
    vi.stubGlobal('fetch', fetchMock);
    bookingAnswer = () => jsonResponse({ referenceCode: 'RO-1001' }, 201);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    document.title = '';
  });

  it('renders the form in Hebrew with the packages as options and the page title', async () => {
    renderPublicApp('/he/booking');
    await findSubmit();

    expect(document.title).toBe(t('meta.pageTitle', { page: t('nav.booking') }));
    expect(document.documentElement.dir).toBe('rtl');
    const options = within(field('package')).getAllByRole('option');
    expect(options.map((option) => option.textContent)).toEqual([
      t('booking.fields.packageAny'),
      'Outdoor session',
      'Studio session',
    ]);
    expect(field('phone')).toHaveAttribute('dir', 'ltr');
    expect(screen.getByText(t('booking.privacy'))).toBeInTheDocument();
  });

  it('shows the required messages on an empty submit and never calls the server', async () => {
    renderPublicApp('/he/booking');
    const submit = await findSubmit();

    await user.click(submit);

    expect(await screen.findByText(t('errors.booking.full_name.required'))).toBeInTheDocument();
    expect(screen.getByText(t('errors.booking.phone.required'))).toBeInTheDocument();
    expect(field('fullName')).toHaveAttribute('aria-invalid', 'true');
    expect(field('phone')).toHaveAttribute('aria-invalid', 'true');
    expect(field('email')).not.toHaveAttribute('aria-invalid');
    expect(bookingPosts()).toHaveLength(0);
  });

  it('shows the phone message for a number that is not Israeli and keeps the form', async () => {
    renderPublicApp('/he/booking');
    const submit = await findSubmit();

    await user.type(field('fullName'), 'Test Parent');
    await user.type(field('phone'), '12345');
    await user.click(submit);

    expect(await screen.findByText(t('errors.booking.phone.invalid'))).toBeInTheDocument();
    expect(screen.queryByText(t('errors.booking.full_name.required'))).not.toBeInTheDocument();
    expect(bookingPosts()).toHaveLength(0);
    expect(submit).toBeEnabled();
  });

  it('maps the field errors of a server 400 onto the phone and email fields', async () => {
    bookingAnswer = () =>
      jsonResponse(
        {
          status: 400,
          errorCode: 'validation.failed',
          traceId: 't',
          errors: { phone: ['booking.phone.invalid'], email: ['booking.email.invalid'] },
        },
        400,
      );
    renderPublicApp('/he/booking');
    const submit = await findSubmit();

    await fillValidForm(user);
    await user.click(submit);

    expect(await screen.findByText(t('errors.booking.phone.invalid'))).toBeInTheDocument();
    expect(screen.getByText(t('errors.booking.email.invalid'))).toBeInTheDocument();
    expect(field('phone')).toHaveAttribute('aria-invalid', 'true');
    expect(field('email')).toHaveAttribute('aria-invalid', 'true');
    expect(field('fullName')).not.toHaveAttribute('aria-invalid');
    expect(bookingPosts()).toHaveLength(1);
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: t('booking.submit') })).toBeEnabled();
  });

  it('shows the thank-you state with the reference code after a 201', async () => {
    renderPublicApp('/he/booking');
    const submit = await findSubmit();

    await fillValidForm(user);
    await user.click(submit);

    const thanks = await screen.findByRole('status', undefined, findTimeout);
    expect(
      within(thanks).getByText(t('booking.thanksText', { reference: 'RO-1001' })),
    ).toBeInTheDocument();
    expect(within(thanks).getByRole('heading', { level: 1 })).toHaveTextContent(
      t('booking.thanksTitle').replace(/[[\]]/g, ''),
    );
    expect(within(thanks).getByRole('link', { name: t('booking.thanksGallery') })).toHaveAttribute(
      'href',
      '/he/gallery',
    );
    expect(screen.queryByRole('button', { name: t('booking.submit') })).not.toBeInTheDocument();
    expect(bookingPosts()[0]).toEqual({
      fullName: 'Test Parent',
      phone: '053-1234567',
      email: 'parent@example.com',
      packageId: OUTDOOR_PACKAGE_ID,
      preferredDate: null,
      childrenCount: null,
      childrenAges: null,
      message: null,
      language: 'He',
    });
  });

  it('shows the rate-limit text as a toast on a 429 and keeps the form for another try', async () => {
    bookingAnswer = () =>
      jsonResponse({ status: 429, errorCode: 'rate_limit.exceeded', traceId: 't' }, 429);
    renderPublicApp('/he/booking');
    const submit = await findSubmit();

    await fillValidForm(user);
    await user.click(submit);

    expect(
      await screen.findByText(t('errors.rate_limit.exceeded'), undefined, findTimeout),
    ).toBeInTheDocument();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: t('booking.submit') })).toBeEnabled();
    expect(field('phone')).not.toHaveAttribute('aria-invalid');
  });
});
