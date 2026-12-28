import { onShortcut } from './ec-shortcut.js';

export { scrollActiveIntoView } from './ec-scroll.js';

// L opens the label box of the page unless a field, a menu or a dialog already has the keys.
export function listen(owner: DotNetObject) {
    return onShortcut(
        document,
        {
            key: 'l',
            when: (event) =>
                !event.defaultPrevented &&
                !(
                    event.target instanceof Element &&
                    event.target.closest('input, textarea, select, [contenteditable]')
                ) &&
                !document.querySelector('dialog[open]'),
        },
        () => {
            void owner.invokeMethodAsync('NotifyShortcut');
        },
    );
}
