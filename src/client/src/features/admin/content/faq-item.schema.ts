import { z } from 'zod';

import type { FaqItemDto, FaqItemRequest, FaqSection } from '@/types/api';

/** The three sections in the order the FAQ page shows them (Domain/Faq/FaqSection.cs). */
export const FAQ_SECTIONS = ['Before', 'During', 'After'] as const satisfies readonly FaqSection[];

export function isFaqSection(value: string): value is FaqSection {
  return (FAQ_SECTIONS as readonly string[]).includes(value);
}

// Every message is an error code under `errors`; the server's FaqRules use the same codes, so a field
// error from either side renders the same text next to the same field. Lengths mirror
// Domain/Faq/FaqItem.cs.
export const faqItemSchema = z.object({
  section: z.enum(FAQ_SECTIONS),
  questionHe: z.string().trim().min(1, 'validation.required').max(200, 'validation.too_long'),
  questionEn: z.string().trim().min(1, 'validation.required').max(200, 'validation.too_long'),
  answerHe: z.string().trim().min(1, 'validation.required').max(2000, 'validation.too_long'),
  answerEn: z.string().trim().min(1, 'validation.required').max(2000, 'validation.too_long'),
  isActive: z.boolean(),
});

export type FaqItemFormValues = z.infer<typeof faqItemSchema>;

/** A new question starts in the section the admin was looking at, shown on the site right away. */
export function emptyFaqItemForm(section: FaqSection): FaqItemFormValues {
  return {
    section,
    questionHe: '',
    questionEn: '',
    answerHe: '',
    answerEn: '',
    isActive: true,
  };
}

export function toFaqItemForm(item: FaqItemDto): FaqItemFormValues {
  return {
    section: item.section,
    questionHe: item.questionHe,
    questionEn: item.questionEn,
    answerHe: item.answerHe,
    answerEn: item.answerEn,
    isActive: item.isActive,
  };
}

/** Create and update share one body; the return type makes the compiler check the form covers it. */
export function toFaqItemRequest(values: FaqItemFormValues): FaqItemRequest {
  return { ...values };
}

const FAQ_ITEM_FIELDS = Object.keys(faqItemSchema.shape);

/** True for the field names the server may report errors on; anything else has no place in the form. */
export function isFaqItemField(field: string): field is keyof FaqItemFormValues {
  return FAQ_ITEM_FIELDS.includes(field);
}
