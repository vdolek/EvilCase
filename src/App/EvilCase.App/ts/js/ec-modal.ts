// The native dialog traps focus and closes on Esc; its close event tells Blazor the state changed.
// A dialog marked data-ec-guarded does not close on Esc: Blazor hears the request and its owner decides.
// An element marked data-ec-keeps-escape handles Escape itself; the dialog must not close on it.
import { required } from './required.js';

function keepEscape(event: KeyboardEvent) {
    if (event.key === 'Escape' && (event.target as Element).closest('[data-ec-keeps-escape]')) event.preventDefault();
}

const owners = new WeakMap<HTMLDialogElement, DotNetObject>();

function requestClose(event: Event) {
    const dialog = event.currentTarget as HTMLDialogElement;
    if (!dialog.hasAttribute('data-ec-guarded')) return;
    event.preventDefault();
    void owners.get(dialog)?.invokeMethodAsync('NotifyCloseRequested');
}

// While the maximize button shows, a double-click on the header of a dialog marked data-ec-maximizable, outside its
// controls, toggles its size.
function toggleSize(event: MouseEvent) {
    const dialog = event.currentTarget as HTMLDialogElement;
    const target = event.target as Element;
    if (!dialog.hasAttribute('data-ec-maximizable')) return;
    // A dialog standing in this one's content is not the window to resize.
    if (target.closest('dialog') !== dialog) return;
    if (!target.closest('.ec-modal-header')?.querySelector('.ec-modal-maximize button')?.getClientRects().length)
        return;
    if (
        target.closest(
            'a, button, input, select, textarea, [contenteditable], .ec-file-rename, .ec-menu-anchor, .ec-popover-anchor',
        )
    )
        return;
    // The double-click selected a word of the title.
    window.getSelection()?.removeAllRanges();
    void owners.get(dialog)?.invokeMethodAsync('ToggleMaximized');
}

// Below lg a sheet with a grip follows a drag of the grip or the header, and closes when let go this many pixels down.
const closeDistance = 48;

function startDrag(event: PointerEvent) {
    const dialog = event.currentTarget as HTMLDialogElement;
    const target = event.target as Element;
    if (!dialog.querySelector('.ec-modal-grip')?.getClientRects().length) return;
    if (!target.closest('.ec-modal-grip, .ec-modal-header') || target.closest('a, button')) return;

    const start = event.clientY;
    const drag = new AbortController();
    const move = (moved: PointerEvent) => {
        dialog.style.translate = `0 ${String(Math.max(0, moved.clientY - start))}px`;
    };
    const end = (ended: PointerEvent) => {
        drag.abort();
        dialog.style.translate = '';
        if (ended.type === 'pointerup' && ended.clientY - start > closeDistance) dialog.close();
    };

    dialog.setPointerCapture(event.pointerId);
    dialog.addEventListener('pointermove', move, { signal: drag.signal });
    dialog.addEventListener('pointerup', end, { signal: drag.signal });
    dialog.addEventListener('pointercancel', end, { signal: drag.signal });
}

// The page does not scroll while any dialog is open; the last one to close returns it to where it stood.
const locks = new Set<HTMLDialogElement>();
let page: { href: string; x: number; y: number } | null = null;

function lockScroll(dialog: HTMLDialogElement) {
    if (locks.size === 0) {
        page = { href: location.href, x: window.scrollX, y: window.scrollY };
        document.documentElement.classList.add('ec-scroll-locked');
    }

    locks.add(dialog);
}

function unlockScroll(dialog: HTMLDialogElement) {
    if (!locks.delete(dialog) || locks.size > 0) return;

    document.documentElement.classList.remove('ec-scroll-locked');

    const { href, x, y } = required(page);

    if (location.href === href && (window.scrollX !== x || window.scrollY !== y)) window.scrollTo(x, y);
}

// Answers the dialog's lock of the page scroll; its release frees a dialog removed while open, which fires no close,
// and hands the focus back to the element that held it before the dialog opened, as a close does.
export function openModal(dialog: HTMLDialogElement, owner: DotNetObject) {
    let opener: HTMLElement | null = null;

    if (!dialog.open) {
        opener = document.activeElement as HTMLElement | null;
        owners.set(dialog, owner);
        dialog.addEventListener('cancel', requestClose);
        dialog.addEventListener('keydown', keepEscape);
        dialog.addEventListener('dblclick', toggleSize);
        dialog.addEventListener('pointerdown', startDrag);
        dialog.addEventListener(
            'close',
            () => {
                unlockScroll(dialog);
                void owner.invokeMethodAsync('NotifyClosed');
            },
            { once: true },
        );
        dialog.showModal();
        dialog.querySelector<HTMLElement>('input:not([type=file]), select, textarea, button')?.focus();
    }

    lockScroll(dialog);

    return {
        release: () => {
            unlockScroll(dialog);
            // A dialog that closed has handed the focus back already. Blazor releases before it removes the dialog.
            if (!dialog.open) return;
            setTimeout(() => {
                if (!dialog.isConnected && opener?.isConnected) opener.focus();
            });
        },
    };
}

export function closeModal(dialog: HTMLDialogElement) {
    if (dialog.open) dialog.close();
}

// A frame that replaced another in a dialog taking the focus the old one held.
export function focusContent(dialog: HTMLDialogElement) {
    if (dialog.open && !dialog.contains(document.activeElement))
        dialog.querySelector<HTMLElement>('input:not([type=file]), select, textarea, button')?.focus();
}
