// Raw colors live only in the theme files (ADR-020); everything else takes them from the tokens.
const colorFunctions = ['rgb', 'rgba', 'hsl', 'hsla', 'hwb', 'lab', 'lch', 'oklab', 'oklch', 'color'];

export default {
  extends: ['stylelint-config-standard-scss'],
  reportNeedlessDisables: true,
  rules: {
    'color-no-hex': true,
    'color-named': 'never',
    'function-disallowed-list': [
      colorFunctions,
      { message: 'Use a color token: raw colors are allowed only in projects/ui/src/tokens/themes.' },
    ],
    // Prettier formats the code; the tokens are grouped with empty lines
    'custom-property-empty-line-before': null,
  },
  overrides: [
    {
      files: ['projects/ui/src/tokens/themes/*.scss'],
      rules: { 'function-disallowed-list': null },
    },
  ],
};
