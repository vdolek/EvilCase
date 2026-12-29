// The open panel of a field, EcDropdown; index.html loads it for the keys.
import { autoUpdate, computePosition, flip, offset, shift } from '../lib/floating-ui/floating-ui.min.js';

// Enter in an open picker never submits its form, and an arrow that opens a select does not scroll the page.
document.addEventListener(
    'keydown',
    (event) => {
        if (!(event.target instanceof HTMLElement)) return;
        const submits =
            event.key === 'Enter' && event.target.matches('input') && event.target.closest('.ec-picker-open');
        const scrolls = event.key.startsWith('Arrow') && event.target.matches('.ec-select-button');
        if (submits || scrolls) event.preventDefault();
    },
    true,
);

// The panel takes a fixed place, so no overflow of a card around it clips it; below lg the stylesheet makes it a
// sheet and ignores the place. Answers once the panel has its first place.
export async function follow(field: HTMLElement, panel: HTMLElement): Promise<{ stop: () => void }> {
    // The gap to the field and to the viewport's edge is the tokens' space-2.
    const gap = parseFloat(getComputedStyle(panel).getPropertyValue('--ec-space-2'));
    const place = async () => {
        panel.style.setProperty('--ec-dropdown-field-width', `${String(field.offsetWidth)}px`);
        const { x, y } = await computePosition(field, panel, {
            placement: 'bottom-start',
            strategy: 'fixed',
            middleware: [offset(gap), flip(), shift({ padding: gap })],
        });
        panel.style.setProperty('--ec-dropdown-x', `${String(x)}px`);
        panel.style.setProperty('--ec-dropdown-y', `${String(y)}px`);
        panel.dataset.placed = '';
    };

    await place();
    const stop = autoUpdate(field, panel, () => void place());

    return { stop };
}
