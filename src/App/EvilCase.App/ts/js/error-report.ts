// The pure part of the error dialog: what opens it, and what its details say.

export interface ErrorReport {
    kind: 'server' | 'browser';
    error: string;
    traceId?: string | null;
    request?: string | null;
    page: string;
    time: string;
    version?: string | null;
    browser: string;
    stack?: string | null;
}

const reasonPhrases: Record<number, string> = {
    500: 'Internal Server Error',
    501: 'Not Implemented',
    502: 'Bad Gateway',
    503: 'Service Unavailable',
    504: 'Gateway Timeout',
    505: 'HTTP Version Not Supported',
    507: 'Insufficient Storage',
};

// A lost connection, an aborted request and a module that could not be fetched are no unexpected error, and neither
// is a call that reached a .NET object already disposed.
const ignoredMessages = [
    'Failed to fetch',
    'NetworkError when attempting to fetch resource',
    'Load failed',
    'network error',
    'error loading dynamically imported module',
    'Importing a module script failed',
    'ResizeObserver loop',
    'There is no tracked object with id',
];

// .NET reports a cancelled call with the exception's text.
const dotNetCancellation = /^(Error: )?System\.(Threading\.Tasks\.TaskCanceled|OperationCanceled)Exception\b/;

// A 502 of the API itself says that an outside source does not answer, and the page tells that; only a proxy's 502, which
// carries no Problem Details, is unexpected.
export function isUnexpected(status: number, contentType: string | null) {
    if (status === 502 && contentType?.startsWith('application/problem+json')) return false;

    return status >= 500 && status <= 599;
}

export function statusText(status: number) {
    return `${String(status)} ${reasonPhrases[status] ?? ''}`.trim();
}

export function isIgnored(error: unknown, message: string) {
    // A script of another origin says nothing and gives no error.
    if ((error === null || error === undefined) && message === 'Script error.') return true;

    const name = error instanceof Error || error instanceof DOMException ? error.name : '';
    if (name === 'AbortError' || name === 'TimeoutError') return true;

    const text = error instanceof Error || error instanceof DOMException ? error.message : message;

    return dotNetCancellation.test(text) || ignoredMessages.some((ignored) => text.includes(ignored));
}

// The text without the query string and the fragment of every address in it; in a stack trace the line and column stay.
export function withoutParameters(text: string, stack = false) {
    return text.replace(/\S+/g, (word) => {
        // Not the question mark that ends a sentence, nor `a?.b` and `#field`.
        const start = word.search(/\?(?=[^.])|(?<=\/.*)#(?=.)/);
        if (start < 0) return word;

        const position = stack ? /:\d+:\d+[),]*$/.exec(word)?.[0] : undefined;

        return word.slice(0, start) + (position ?? '');
    });
}

// The path of a request to the API of the app, without the query string; null for any other request.
export function apiPath(url: string, base: string) {
    const request = new URL(url, base);
    const api = new URL('api/', base);

    return request.origin === api.origin && request.pathname.startsWith(api.pathname) ? request.pathname : null;
}

// The trace id of Problem Details: the second part of a traceparent, or the value itself.
export function traceIdOf(problem: unknown) {
    const value = typeof problem === 'object' && problem !== null && 'traceId' in problem ? problem.traceId : null;
    if (typeof value !== 'string') return null;

    const parts = value.split('-');
    const id = parts.length === 4 ? (parts[1] ?? '') : value;

    return /^[0-9a-f]{32}$/i.test(id) ? id : null;
}

export function browserName(userAgent: string) {
    // The order matters: Edge names Chrome and Safari too, Chrome names Safari.
    const browsers: [string, RegExp][] = [
        ['Edge', /Edg(?:e|A|iOS)?\/(\d+)/],
        ['Firefox', /(?:Firefox|FxiOS)\/(\d+)/],
        ['Chrome', /(?:Chrome|CriOS)\/(\d+)/],
        ['Safari', /Version\/(\d+)[\d.]*.*Safari\//],
    ];
    const found = browsers.find(([, pattern]) => pattern.test(userAgent));
    // Another browser built on the same engine names itself and is not one of these.
    if (!found || /OPR\/|SamsungBrowser\//.test(userAgent)) return userAgent;

    const [name, pattern] = found;
    const version = pattern.exec(userAgent)?.[1] ?? '';
    const systems: [string, RegExp][] = [
        ['Windows', /Windows/],
        ['Android', /Android/],
        ['iOS', /iPhone|iPad|iPod/],
        ['macOS', /Mac OS X/],
        ['Linux', /Linux/],
    ];
    const system = systems.find(([, systemPattern]) => systemPattern.test(userAgent))?.[0];

    return system === undefined ? `${name} ${version}` : `${name} ${version}, ${system}`;
}

// The rows of the details in their order; a row with nothing to say is left out.
export function reportRows(report: ErrorReport): [string, string][] {
    const rows: [string, string | null | undefined][] = [
        ['Chyba', report.error],
        ['ID trasy', report.traceId],
        ['Požadavek', report.request],
        ['Stránka', report.page],
        ['Čas', report.time],
        ['Verze', report.version],
        ['Prohlížeč', report.browser],
    ];

    return rows.filter((row): row is [string, string] => Boolean(row[1]));
}

export function reportText(report: ErrorReport) {
    const rows = reportRows(report)
        .map(([label, value]) => `${label}: ${value}`)
        .join('\n');

    return report.stack ? `${rows}\n\n${report.stack}` : rows;
}
