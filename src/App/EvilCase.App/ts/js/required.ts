// A value the caller knows is there; a missing one is a bug.
export function required<T>(value: T | null | undefined): T {
    if (value === null || value === undefined) throw new Error('A required value is missing.');

    return value;
}
