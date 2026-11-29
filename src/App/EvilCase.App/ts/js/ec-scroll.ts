// Keeps the scroll position of an element across a stretch in which it is not rendered.
export function top(element: HTMLElement): number {
    return element.scrollTop;
}

// Ctrl+F in a dialog that holds the tree opens the tree's own search instead of the browser's.
export function onFind(owner: DotNetObject) {
    const handler = (event: KeyboardEvent) => {
        if (!(event.ctrlKey || event.metaKey) || event.altKey || event.key.toLowerCase() !== 'f') return;
        const dialogs = document.querySelectorAll('dialog[open]');
        if (!dialogs[dialogs.length - 1]?.querySelector('.ec-case-files-stage')) return;

        event.preventDefault();
        owner.invokeMethodAsync('OpenSearch');
    };

    document.addEventListener('keydown', handler);

    return { release: () => document.removeEventListener('keydown', handler) };
}

// The element may still be hidden while its dialog opens, so the position is set once it has a height.
export function restore(element: HTMLElement, position: number) {
    let tries = 0;

    const apply = () => {
        if (element.isConnected && element.clientHeight === 0 && tries++ < 20) {
            requestAnimationFrame(apply);
            return;
        }

        element.scrollTop = position;
    };

    apply();
}
