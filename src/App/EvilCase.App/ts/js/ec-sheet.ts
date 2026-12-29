// Below lg every sheet with an EcSheetGrip follows a finger that drags its grip or its head down, and closes when let
// go past a third of its height or after a quick flick; otherwise it returns. index.html loads it.
const closeShare = 1 / 3;
const flickDistance = 24;
const flickSpeed = 0.3; // px/ms

document.addEventListener('pointerdown', (event) => {
    if (!(event.target instanceof Element) || event.target.closest('a, button, input, label')) return;

    const handle = event.target.closest('.ec-sheet-grip, .ec-sheet-handle');
    const grip = handle?.parentElement?.querySelector<HTMLElement>(':scope > .ec-sheet-grip');
    // A window's grip stands in its frame; any other sheet, also one open inside a window, is the grip's parent.
    const sheet = grip?.matches('.ec-modal-frame > .ec-sheet-grip') ? grip.closest('dialog') : grip?.parentElement;
    // From lg up the grip is not shown and the panel is no sheet.
    if (!grip?.getClientRects().length || !sheet) return;

    const { clientY: start, timeStamp: pressed, pointerId } = event;
    const drag = new AbortController();
    const dragged = (moved: PointerEvent) => Math.max(0, moved.clientY - start);
    const move = (moved: PointerEvent) => {
        sheet.style.translate = `0 ${String(dragged(moved))}px`;
    };
    const end = (ended: PointerEvent) => {
        drag.abort();
        const distance = dragged(ended);
        const flicked = distance > flickDistance && distance / (ended.timeStamp - pressed) > flickSpeed;
        if (ended.type === 'pointerup' && (flicked || distance > sheet.offsetHeight * closeShare))
            grip.querySelector('span')?.click();
        // A sheet that closes a moment later does not jump back up before it does.
        setTimeout(() => (sheet.style.translate = ''), 50);
    };

    sheet.setPointerCapture(pointerId);
    sheet.addEventListener('pointermove', move, { signal: drag.signal });
    sheet.addEventListener('pointerup', end, { signal: drag.signal });
    sheet.addEventListener('pointercancel', end, { signal: drag.signal });
});
