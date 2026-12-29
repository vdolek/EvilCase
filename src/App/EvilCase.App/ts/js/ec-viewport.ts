// Below lg, where the mobile layout holds.
export function isMobile(): boolean {
    return window.matchMedia('(max-width: 991.98px)').matches;
}
