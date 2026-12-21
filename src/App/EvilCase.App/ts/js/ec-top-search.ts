import { onShortcut } from './ec-shortcut.js';

export { scrollActiveIntoView } from './ec-scroll.js';

// Ctrl K and Cmd K focus the field wherever the page is; the arrows and Enter never move its caret or submit.
export function attach(field: HTMLInputElement) {
    const keepCaret = (event: KeyboardEvent) => {
        if (event.key === 'ArrowDown' || event.key === 'ArrowUp' || event.key === 'Enter') event.preventDefault();
    };
    const shortcut = onShortcut(document, { key: 'k', command: true }, () => {
        field.focus();
        field.select();
    });

    field.addEventListener('keydown', keepCaret);

    return {
        release: () => {
            field.removeEventListener('keydown', keepCaret);
            shortcut.release();
        },
    };
}
