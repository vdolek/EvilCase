// A key pressed alone or, with command, with Ctrl or Cmd; never with Alt.
export interface Shortcut {
    key: string;
    command?: boolean;
    // The press is the shortcut's only when this holds.
    when?: (event: KeyboardEvent) => boolean;
}

export interface Release {
    release: () => void;
}

// Runs run on each press of shortcut on target, which then does nothing else, until release or until signal aborts.
export function onShortcut(target: EventTarget, shortcut: Shortcut, run: () => void, signal?: AbortSignal): Release {
    const handler = (event: Event) => {
        // A browser's autofill fires keydown as a plain Event.
        if (
            !(event instanceof KeyboardEvent) ||
            event.altKey ||
            (event.ctrlKey || event.metaKey) !== (shortcut.command ?? false)
        )
            return;
        // An autofill sends a key event without a key.
        if (
            typeof event.key !== 'string' ||
            event.key.toLowerCase() !== shortcut.key ||
            shortcut.when?.(event) === false
        )
            return;
        event.preventDefault();
        run();
    };

    target.addEventListener('keydown', handler, { signal });

    return {
        release: () => {
            target.removeEventListener('keydown', handler);
        },
    };
}

// Ctrl+S or Cmd+S anywhere in the dialog of host asks owner to save while editable holds, until signal aborts.
export function onSave(
    host: HTMLElement,
    owner: DotNetObject,
    signal: AbortSignal,
    editable: () => boolean = () => true,
) {
    const dialog = host.closest('dialog');
    if (dialog)
        onShortcut(
            dialog,
            { key: 's', command: true, when: editable },
            () => {
                void owner.invokeMethodAsync('NotifySave');
            },
            signal,
        );
}

// Ctrl+F or Cmd+F in the dialog on top that holds element asks owner to open its search instead of the browser's.
export function onFind(element: HTMLElement, owner: DotNetObject): Release {
    return onShortcut(
        document,
        {
            key: 'f',
            command: true,
            when: () => {
                const dialogs = document.querySelectorAll('dialog[open]');
                return Array.from(dialogs).at(-1)?.contains(element) ?? false;
            },
        },
        () => {
            void owner.invokeMethodAsync('NotifyFind');
        },
    );
}
