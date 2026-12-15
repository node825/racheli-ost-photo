// Friendly names over the types generated from the server's OpenAPI document (`npm run gen:api`).
// No DTO is written by hand: when the server changes, regenerate and the compiler finds every call site.
import type { components, operations } from '@/api/generated/openapi';

type Schemas = components['schemas'];

export type CategoryDto = Schemas['CategoryDto'];
export type PhotoDto = Schemas['PhotoDto'];
export type PhotoUrls = Schemas['PhotoUrls'];
export type PagedPhotos = Schemas['PagedResultOfPhotoDto'];
export type PackageDto = Schemas['PackageDto'];
export type PackageFeatureDto = Schemas['PackageFeatureDto'];
export type TestimonialDto = Schemas['TestimonialDto'];
export type FaqItemDto = Schemas['FaqItemDto'];
export type FaqSectionDto = Schemas['FaqSectionDto'];
export type SiteSettingsDto = Schemas['SiteSettingsDto'];
export type CreateBookingRequestCommand = Schemas['CreateBookingRequestCommand'];
export type BookingRequestCreatedDto = Schemas['BookingRequestCreatedDto'];
export type RecordClientLogCommand = Schemas['RecordClientLogCommand'];
export type ProblemDetails = Schemas['ProblemDetails'];
export type LoginRequest = Schemas['LoginRequest'];
export type LoginResponseDto = Schemas['LoginResponseDto'];
export type AdminUserDto = Schemas['AdminUserDto'];
export type DashboardSummaryDto = Schemas['DashboardSummaryDto'];

/** The server's language enum values, as they travel in JSON. */
export type ApiLanguage = CreateBookingRequestCommand['language'];

export type FaqSection = FaqSectionDto['section'];

// Admin area: the DTOs only admins see and the request bodies of every admin command.
export type BookingRequestDto = Schemas['BookingRequestDto'];
export type PagedBookingRequests = Schemas['PagedResultOfBookingRequestDto'];
export type BookingStatus = Schemas['BookingStatus'];
export type SortOrderItem = Schemas['SortOrderItem'];
export type PackageFeatureInput = Schemas['PackageFeatureInput'];
export type UpdatePhotoRequest = Schemas['UpdatePhotoRequest'];
export type SetPhotoPublishedRequest = Schemas['SetPhotoPublishedRequest'];
export type CreateCategoryRequest = Schemas['CreateCategoryRequest'];
export type UpdateCategoryRequest = Schemas['UpdateCategoryRequest'];
export type SetCategoryActiveRequest = Schemas['SetCategoryActiveRequest'];
export type CreatePackageRequest = Schemas['CreatePackageRequest'];
export type UpdatePackageRequest = Schemas['UpdatePackageRequest'];
export type SetPackageActiveRequest = Schemas['SetPackageActiveRequest'];
export type ChangeBookingStatusRequest = Schemas['ChangeBookingStatusRequest'];
export type UpdateBookingNotesRequest = Schemas['UpdateBookingNotesRequest'];
export type CreateTestimonialRequest = Schemas['CreateTestimonialRequest'];
export type UpdateTestimonialRequest = Schemas['UpdateTestimonialRequest'];
export type SetTestimonialPublishedRequest = Schemas['SetTestimonialPublishedRequest'];
export type FaqItemRequest = Schemas['FaqItemRequest'];
export type UpdateSiteSettingsRequest = Schemas['UpdateSiteSettingsRequest'];

/**
 * The admin photo grid's status filter (`All`, `Published`, `Unpublished`), taken from the `status` query
 * parameter of GET /admin/photos rather than written out, so a renamed value fails to compile here.
 */
export type PhotoStatusFilter = NonNullable<
  NonNullable<operations['AdminGetPhotos']['parameters']['query']>['status']
>;
