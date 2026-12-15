import type { ApiError } from '@/lib/api-error';

/**
 * The server's upload rules (`ImageSignatures` and `UploadPhotosValidator`), mirrored so an obviously bad
 * batch is refused before a 200 MB request leaves the browser. The server stays the authority: it checks the
 * bytes as well as these numbers, and its error codes are the ones shown here.
 */
export const UPLOAD_LIMITS = {
  maxFiles: 10,
  maxFileSizeBytes: 20 * 1024 * 1024,
  acceptedTypes: ['image/jpeg', 'image/png', 'image/webp'],
} as const;

/** The `accept` attribute of the file input. */
export const UPLOAD_ACCEPT = UPLOAD_LIMITS.acceptedTypes.join(',');

export interface FileProblem {
  /** Position in the batch, which is how the server names a file (`files[2]`). */
  index: number;
  name: string;
  /** A server error code such as `photo.file.too_large`. */
  code: string;
}

export interface UploadRejection {
  /** A problem with the batch as a whole, such as too many files; null when only single files failed. */
  batchCode: string | null;
  files: FileProblem[];
}

function isAcceptedType(type: string): boolean {
  return (UPLOAD_LIMITS.acceptedTypes as readonly string[]).includes(type);
}

/** Checks a batch the way the server will; null means it may be sent. */
export function checkUploadFiles(files: readonly File[]): UploadRejection | null {
  if (files.length === 0 || files.length > UPLOAD_LIMITS.maxFiles) {
    return { batchCode: 'photo.files.count_invalid', files: [] };
  }

  const problems: FileProblem[] = [];

  files.forEach((file, index) => {
    const code = !isAcceptedType(file.type)
      ? 'photo.file.unsupported_type'
      : file.size === 0
        ? 'photo.file.empty'
        : file.size > UPLOAD_LIMITS.maxFileSizeBytes
          ? 'photo.file.too_large'
          : null;

    if (code) {
      problems.push({ index, name: file.name, code });
    }
  });

  return problems.length > 0 ? { batchCode: null, files: problems } : null;
}

const FILE_FIELD = /^files\[(\d+)\]/;

/**
 * Reads a failed upload. Field errors named `files[i]` (or `files[i].length` and friends) mark the file at
 * that position; anything else, or an error without fields, is a problem with the whole batch.
 */
export function rejectionFromApiError(error: ApiError, files: readonly File[]): UploadRejection {
  const problems: FileProblem[] = [];
  let batchCode: string | null = null;

  for (const [field, codes] of Object.entries(error.fieldErrors)) {
    const code = codes[0];

    if (!code) {
      continue;
    }

    const match = FILE_FIELD.exec(field);
    const index = match ? Number(match[1]) : Number.NaN;
    const file = files[index];

    if (file) {
      problems.push({ index, name: file.name, code });
    } else {
      batchCode ??= code;
    }
  }

  if (problems.length === 0 && batchCode === null) {
    batchCode = error.errorCode;
  }

  problems.sort((a, b) => a.index - b.index);

  return { batchCode, files: problems };
}
