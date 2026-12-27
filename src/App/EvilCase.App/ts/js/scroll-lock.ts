import { required } from './required.js';

// The page does not scroll while any dialog is open; the last one to close returns it to where it stood.
const locks = new Set<HTMLDialogElement>();
let page: { href: string; x: number; y: number } | null = null;

export function lockScroll(dialog: HTMLDialogElement) {
    if (locks.size === 0) {
        page = { href: location.href, x: window.scrollX, y: window.scrollY };
        document.documentElement.classList.add('ec-scroll-locked');
    }

    locks.add(dialog);
}

export function unlockScroll(dialog: HTMLDialogElement) {
    if (!locks.delete(dialog) || locks.size > 0) return;

    document.documentElement.classList.remove('ec-scroll-locked');

    const { href, x, y } = required(page);

    if (location.href === href && (window.scrollX !== x || window.scrollY !== y)) window.scrollTo(x, y);
}
