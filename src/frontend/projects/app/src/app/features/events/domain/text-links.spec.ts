import { splitLinks } from './text-links';

const linksOf = (text: string) => splitLinks(text).flatMap(({ url }) => url ?? []);

describe('Links in a text', () => {
  it('keeps the text around a link', () => {
    expect(splitLinks('План:\nhttps://example.com/plan, читайте')).toEqual([
      { text: 'План:\n' },
      { text: 'https://example.com/plan', url: 'https://example.com/plan' },
      { text: ', читайте' },
    ]);
  });

  it.each([
    ['(см. https://example.com/a)', 'https://example.com/a'],
    ['https://example.com/a_(b)', 'https://example.com/a_(b)'],
    ['Адрес https://example.com.', 'https://example.com'],
  ])('leaves the marks of the sentence out: %s', (text, url) => {
    expect(linksOf(text)).toEqual([url]);
  });

  it.each(['javascript:alert(1)', 'example.com', 'https://', ''])('does not make a link of "%s"', (text) => {
    expect(linksOf(text)).toEqual([]);
  });
});
