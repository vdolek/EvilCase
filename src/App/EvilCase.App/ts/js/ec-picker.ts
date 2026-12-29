// The panel of EcPicker; index.html loads it. Enter in an open picker never submits its form, and the panel floats
// under its field.
import { autoUpdate, computePosition, flip, offset, shift } from '../lib/floating-ui/floating-ui.min.js';

document.addEventListener(
    'keydown',
    (event) => {
        if (
            event.key === 'Enter' &&
            event.target instanceof HTMLInputElement &&
            event.target.closest('.ec-picker-open')
        )
            event.preventDefault();
    },
    true,
);

// The panel takes a fixed place, so no overflow of a card around it clips it; below lg the stylesheet makes it a
// sheet and ignores the place.
export function follow(field: HTMLElement, panel: HTMLElement): { stop: () => void } {
    // The gap to the field and to the viewport's edge is the tokens' space-2.
    const gap = parseFloat(getComputedStyle(panel).getPropertyValue('--ec-space-2'));
    const stop = autoUpdate(field, panel, () => {
        void computePosition(field, panel, {
            placement: 'bottom-start',
            strategy: 'fixed',
            middleware: [offset(gap), flip(), shift({ padding: gap })],
        }).then(({ x, y }) => {
            panel.style.setProperty('--ec-picker-x', `${String(x)}px`);
            panel.style.setProperty('--ec-picker-y', `${String(y)}px`);
            panel.dataset.placed = '';
        });
    });

    return { stop };
}
