let last = 0;

/** An id for the attributes that connect elements: `for`, `aria-labelledby`, `aria-controls`. */
export const nextId = (prefix: string): string => `vyat-${prefix}-${String(++last)}`;
