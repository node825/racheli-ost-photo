/**
 * A stand-in for XMLHttpRequest. It records what the HTTP client does (`open`, `setRequestHeader`, `send`)
 * and lets the test play the server: `progress`, `respond`, `fail` and `abort` fire the handlers the client
 * installed. Install it with `vi.stubGlobal('XMLHttpRequest', FakeXmlHttpRequest)` and read `last`.
 */
export class FakeXmlHttpRequest {
  static instances: FakeXmlHttpRequest[] = [];

  method = '';
  url = '';
  readonly requestHeaders: Record<string, string> = {};
  sentBody: Document | XMLHttpRequestBodyInit | null = null;
  status = 0;
  responseText = '';
  responseHeaders: Record<string, string> = {};

  readonly upload = { onprogress: null as ((event: ProgressEvent) => void) | null };
  onload: (() => void) | null = null;
  onerror: (() => void) | null = null;
  onabort: (() => void) | null = null;

  constructor() {
    FakeXmlHttpRequest.instances.push(this);
  }

  static reset(): void {
    FakeXmlHttpRequest.instances = [];
  }

  /** The request the client created most recently. */
  static get last(): FakeXmlHttpRequest {
    const last = FakeXmlHttpRequest.instances.at(-1);

    if (!last) {
      throw new Error('No XMLHttpRequest was created.');
    }

    return last;
  }

  open(method: string, url: string): void {
    this.method = method;
    this.url = url;
  }

  setRequestHeader(name: string, value: string): void {
    this.requestHeaders[name] = value;
  }

  getResponseHeader(name: string): string | null {
    return this.responseHeaders[name] ?? null;
  }

  send(body?: Document | XMLHttpRequestBodyInit | null): void {
    this.sentBody = body ?? null;
  }

  abort(): void {
    this.onabort?.();
  }

  /** Plays the browser reporting that `loaded` of `total` bytes have left. */
  progress(loaded: number, total: number): void {
    this.upload.onprogress?.({ lengthComputable: true, loaded, total } as ProgressEvent);
  }

  /** Plays the server answering; `body` is serialised as JSON, or left empty when undefined. */
  respond(status: number, body?: unknown, headers: Record<string, string> = {}): void {
    this.status = status;
    this.responseText = body === undefined ? '' : JSON.stringify(body);
    this.responseHeaders = headers;
    this.onload?.();
  }

  /** Plays a network failure: the request never reached the server. */
  fail(): void {
    this.onerror?.();
  }
}
