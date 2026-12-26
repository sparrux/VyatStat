export interface TextPart {
  readonly text: string;
  /** The address when this part is a link. */
  readonly url?: string;
}

const LINK = /https?:\/\/[^\s<>"«»]+/gi;
/** A mark after a link belongs to the sentence. A closing bracket does too, unless it was opened inside the link. */
const TAIL = /[.,;:!?…'*]+$/;

function withoutTail(link: string): string {
  const url = link.replace(TAIL, '');
  return url.endsWith(')') && !url.includes('(') ? withoutTail(url.slice(0, -1)) : url;
}

/** Finds the links in a plain text. Joined together, the parts are the same text. */
export function splitLinks(text: string): TextPart[] {
  const parts: TextPart[] = [];
  let end = 0;
  for (const { 0: found, index } of text.matchAll(LINK)) {
    const url = withoutTail(found);
    if (!URL.canParse(url)) {
      continue;
    }
    if (index > end) {
      parts.push({ text: text.slice(end, index) });
    }
    parts.push({ text: url, url });
    end = index + url.length;
  }
  return end < text.length ? [...parts, { text: text.slice(end) }] : parts;
}
