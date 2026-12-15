// Local ESLint plugin: fails the build when a source file contains Hebrew characters.
// Display text belongs in src/i18n/locales/he.json; code, comments and identifiers stay English.
// The Hebrew Unicode block (U+0590 to U+05FF) is built from character codes so this file passes its own rule.
const HEBREW_CHARACTERS = new RegExp(
  '[' + String.fromCharCode(0x0590) + '-' + String.fromCharCode(0x05ff) + ']',
);

const noHebrewCharacters = {
  meta: {
    type: 'problem',
    docs: {
      description: 'Hebrew text belongs in the locale files, never in source code.',
    },
    schema: [],
    messages: {
      hebrew:
        'Hebrew characters are not allowed in source files. Move the text to src/i18n/locales/he.json and use t().',
    },
  },
  create(context) {
    return {
      Program() {
        const lines = context.sourceCode.text.split('\n');

        lines.forEach((line, index) => {
          const match = HEBREW_CHARACTERS.exec(line);
          if (match) {
            context.report({
              loc: {
                start: { line: index + 1, column: match.index },
                end: { line: index + 1, column: line.length },
              },
              messageId: 'hebrew',
            });
          }
        });
      },
    };
  },
};

export default {
  meta: { name: 'no-hebrew', version: '1.0.0' },
  rules: { 'no-hebrew-characters': noHebrewCharacters },
};
