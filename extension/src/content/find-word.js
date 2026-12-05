// @ts-check
// Finds the word under a point of the page, and the sentence that word sits in. It also
// remembers where each character of that sentence is in the page, so that words of the
// sentence can be lit up later.

/**
 * @typedef {object} PointedWord
 * @property {string} word       The word, exactly as it appears in the sentence.
 * @property {number} wordStart  Where the word starts in the sentence, counted from 0.
 * @property {string} sentence   The whole sentence.
 * @property {string} before     The sentence before it in the same block, or "".
 * @property {string} after      The sentence after it in the same block, or "".
 * @property {Element} block     The paragraph, heading, list item... the word sits in.
 * @property {(start: number, length: number) => Range | null} placeOf
 *   Where a stretch of the sentence is in the page: `start` is counted like `wordStart`.
 */

/** A word is made of letters and digits; apostrophes and hyphens inside it belong to it. */
const WORD_CHARACTER = /[\p{L}\p{N}'’-]/u;
const JOINER = /['’-]/;
const LATIN_LETTER = /\p{Script=Latin}/u;

/** Elements whose text is never part of what the reader reads. */
const NOT_READ = new Set(['SCRIPT', 'STYLE', 'NOSCRIPT', 'TEMPLATE', 'TEXTAREA', 'SELECT']);

/**
 * A full stop after one of these does not end a sentence. The browser's sentence
 * splitter breaks after them when a capital letter follows ("Mr. Carter").
 */
const ABBREVIATION_AT_END = /(?:^|[\s(\[“"'‘])(?:Mr|Mrs|Ms|Dr|Prof|St|Sr|Jr|Gen|Col|Lt|Sgt|Rev|Mt|vs|e\.g|i\.e|\p{Lu})\.\s*$/u;

/** How much of the sentence before and after goes along as context. */
const CONTEXT_LENGTH = 300;

/**
 * The word at a point of the window and its sentence, or null when there is no
 * word with a Latin letter exactly there.
 *
 * @param {number} x
 * @param {number} y
 * @returns {PointedWord | null}
 */
function findPointedWord(x, y) {
  const caret = document.caretPositionFromPoint(x, y);
  if (!caret || !(caret.offsetNode instanceof Text)) return null;
  const node = caret.offsetNode;

  // The caret sits between two characters; the point may be over either of them.
  for (const at of [caret.offset, caret.offset - 1]) {
    const span = wordAround(node.data, at);
    if (!span || !isOver(node, span.start, span.end, x, y)) continue;
    const word = node.data.slice(span.start, span.end);
    return LATIN_LETTER.test(word) ? withSentence(node, span.start, word) : null;
  }
  return null;
}

/**
 * The edges of the word that holds the character at `at`.
 *
 * @param {string} text
 * @param {number} at
 */
function wordAround(text, at) {
  if (at < 0 || at >= text.length || !WORD_CHARACTER.test(text[at])) return null;
  let start = at;
  let end = at + 1;
  while (start > 0 && WORD_CHARACTER.test(text[start - 1])) start--;
  while (end < text.length && WORD_CHARACTER.test(text[end])) end++;
  // An apostrophe or hyphen at an edge is punctuation, not part of the word.
  while (start < end && JOINER.test(text[start])) start++;
  while (end > start && JOINER.test(text[end - 1])) end--;
  return start <= at && at < end ? { start, end } : null;
}

/**
 * Whether the point is over these characters as they are drawn. The caret alone is
 * not enough: next to a line, it snaps to the nearest text.
 *
 * @param {Text} node
 * @param {number} start
 * @param {number} end
 * @param {number} x
 * @param {number} y
 */
function isOver(node, start, end, x, y) {
  const range = document.createRange();
  range.setStart(node, start);
  range.setEnd(node, end);
  return [...range.getClientRects()].some(
    (box) => x >= box.left - 1 && x <= box.right + 1 && y >= box.top - 1 && y <= box.bottom + 1);
}

/**
 * @param {Text} node
 * @param {number} startInNode
 * @param {string} word
 * @returns {PointedWord | null}
 */
function withSentence(node, startInNode, word) {
  const block = blockOf(node);
  const { text, index, placeOf } = textOfBlock(block, node, startInNode);
  if (index < 0) return null;
  const parts = sentencesOf(text);
  const at = parts.findIndex((part) => index >= part.start && index < part.end);
  if (at < 0) return null;

  const raw = text.slice(parts[at].start, parts[at].end);
  const lead = raw.length - raw.trimStart().length;
  const before = at > 0 ? text.slice(parts[at - 1].start, parts[at - 1].end).trim() : '';
  const after = at + 1 < parts.length ? text.slice(parts[at + 1].start, parts[at + 1].end).trim() : '';
  const sentenceStart = parts[at].start + lead;
  const sentence = raw.trim();
  return {
    word,
    wordStart: index - sentenceStart,
    sentence,
    before: before.slice(-CONTEXT_LENGTH),
    after: after.slice(0, CONTEXT_LENGTH),
    block,
    placeOf: (start, length) =>
      start >= 0 && length > 0 && start + length <= sentence.length ? placeOf(sentenceStart + start, length) : null,
  };
}

/**
 * The block a piece of text belongs to: its paragraph, heading, list item, table cell...
 *
 * @param {Node} node
 */
function blockOf(node) {
  let element = node.parentElement;
  while (element && element !== document.body && isInline(element)) element = element.parentElement;
  return element ?? document.body;
}

/** @param {Element} element */
function isInline(element) {
  const display = getComputedStyle(element).display;
  return display.startsWith('inline') || display === 'contents' || display.startsWith('ruby');
}

/**
 * The text of a block as the reader sees it: runs of spaces and line ends in the page's
 * source become one space, and a line break or an inner block becomes a line end.
 * Also says where the character at `targetOffset` of `target` landed in that text, and
 * gives back `placeOf`, which finds a stretch of that text in the page again.
 *
 * @param {Element} block
 * @param {Text} target
 * @param {number} targetOffset
 */
function textOfBlock(block, target, targetOffset) {
  /** @type {string[]} */
  const out = [];
  // Where each character of `out` came from. A line end comes from no character of the page.
  /** @type {(Text | null)[]} */
  const nodes = [];
  /** @type {number[]} */
  const offsets = [];
  const put = (/** @type {string} */ c, /** @type {Text | null} */ node, /** @type {number} */ offset) => {
    out.push(c);
    nodes.push(node);
    offsets.push(offset);
  };
  let index = -1;
  /** @type {Element | null} */
  let lastOwner = null;
  /** @type {Map<Element, Element>} */
  const owners = new Map();

  const lineEnd = () => {
    if (out.at(-1) === ' ') {
      out.pop();
      nodes.pop();
      offsets.pop();
    }
    if (out.length > 0 && out.at(-1) !== '\n') put('\n', null, 0);
  };

  const walker = document.createTreeWalker(block, NodeFilter.SHOW_TEXT | NodeFilter.SHOW_ELEMENT, {
    acceptNode: (node) =>
      node instanceof Element && NOT_READ.has(node.tagName) ? NodeFilter.FILTER_REJECT : NodeFilter.FILTER_ACCEPT,
  });
  for (let node = walker.nextNode(); node; node = walker.nextNode()) {
    if (node instanceof Element) {
      if (node.tagName === 'BR') lineEnd();
      continue;
    }
    if (!(node instanceof Text) || !node.parentElement) continue;

    // Text of an inner block, and the text after it, is not the same paragraph.
    let owner = owners.get(node.parentElement);
    if (!owner) owners.set(node.parentElement, owner = blockOf(node));
    if (owner !== lastOwner) lineEnd();
    lastOwner = owner;

    const data = node.data;
    for (let i = 0; i < data.length; i++) {
      if (node === target && i === targetOffset) index = out.length;
      const c = data[i];
      if (/\s/.test(c)) {
        if (out.length > 0 && out.at(-1) !== ' ' && out.at(-1) !== '\n') put(' ', node, i);
      } else {
        put(c, node, i);
      }
    }
  }
  return {
    text: out.join(''),
    index,
    /**
     * The stretch of the page that these characters of the text came from.
     *
     * @param {number} start
     * @param {number} length
     */
    placeOf(start, length) {
      let first = -1;
      let last = -1;
      for (let i = start; i < start + length && i < out.length; i++) {
        if (!nodes[i]) continue;
        if (first < 0) first = i;
        last = i;
      }
      const from = nodes[first];
      const to = nodes[last];
      if (!from || !to) return null;
      try {
        const range = document.createRange();
        range.setStart(from, offsets[first]);
        range.setEnd(to, offsets[last] + 1);
        return range;
      } catch {
        return null;   // the page has changed this text since the click
      }
    },
  };
}

/**
 * Splits a block's text into sentences with the browser's own splitter, then joins
 * back the pieces it cut after an abbreviation.
 *
 * @param {string} text
 * @returns {{ start: number, end: number }[]}
 */
function sentencesOf(text) {
  /** @type {{ start: number, end: number }[]} */
  const parts = [];
  for (const piece of new Intl.Segmenter('en', { granularity: 'sentence' }).segment(text)) {
    const last = parts.at(-1);
    if (last && ABBREVIATION_AT_END.test(text.slice(last.start, last.end)) && !text.slice(last.start, last.end).endsWith('\n')) {
      last.end = piece.index + piece.segment.length;
    } else {
      parts.push({ start: piece.index, end: piece.index + piece.segment.length });
    }
  }
  return parts;
}
