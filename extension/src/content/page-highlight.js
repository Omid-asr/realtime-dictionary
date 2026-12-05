// @ts-check
// Lights up words in the page itself while the panel is open. It uses the browser's own
// highlight feature, which paints over stretches of text without adding or changing
// any element of the page.

const HIGHLIGHT_NAME = 'realtime-dictionary';

/** The highlight's colour on a light page and on a dark one. The text keeps its own colour. */
const HIGHLIGHT_COLOURS = /** @type {const} */ ({
  light: '#ffe68f',
  dark: 'rgba(255, 210, 80, .3)',
});

/** The one rule that gives the highlight its colour, while a highlight is on. @type {CSSStyleSheet | null} */
let highlightStyles = null;

/**
 * Lights up these stretches of the page, in place of what was lit up before.
 *
 * @param {Range[]} places
 * @param {Look} look
 */
function showPageHighlight(places, look) {
  clearPageHighlight();
  if (places.length === 0) return;
  highlightStyles = new CSSStyleSheet();
  highlightStyles.replaceSync(`::highlight(${HIGHLIGHT_NAME}) { background-color: ${HIGHLIGHT_COLOURS[look]}; }`);
  document.adoptedStyleSheets = [...document.adoptedStyleSheets, highlightStyles];
  CSS.highlights.set(HIGHLIGHT_NAME, new Highlight(...places));
}

/** Takes the highlight away and leaves the page's styles as they were. */
function clearPageHighlight() {
  CSS.highlights.delete(HIGHLIGHT_NAME);
  if (!highlightStyles) return;
  document.adoptedStyleSheets = document.adoptedStyleSheets.filter((sheet) => sheet !== highlightStyles);
  highlightStyles = null;
}
