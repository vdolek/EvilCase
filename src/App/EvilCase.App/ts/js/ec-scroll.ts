// Keeps the scroll position of an element across a stretch in which it is not rendered.
export function top(element: HTMLElement): number {
    return element.scrollTop;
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

// The active option of list, marked aria-selected, comes into view.
export function scrollActiveIntoView(list: Element | null) {
    list?.querySelector('[aria-selected="true"]')?.scrollIntoView({ block: 'nearest' });
}
