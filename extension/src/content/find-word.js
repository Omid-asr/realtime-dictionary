// @ts-check
// Finds the word under a point of the page, and the sentence that word sits in. It also
// remembers where each character of that sentence is in the page, so that words of the
// sentence can be lit up later. It also tells whether a point is on the text the reader
// has selected.

/**
 * @typedef {object} PointedWord
 * @property {string} word       The word, exactly as it appears in the sentence.
 * @property {number} wordStart  Where the word starts in the sentence, counted from 0.
 * @property {string} sentence   The whole sentence; for a heading, a caption, a list item, a table cell, a button or a label, its whole text.
 * @property {string} before     A little of the text before the sentence: the sentence before it, or "".
 * @property {string} after      A little of the text after the sentence: the sentence after it, or "".
 * @property {string} paragraph  The text of the block around the sentence, as much of it as tells its language.
 * @property {Element} block     The paragraph, heading, list item... the word sits in.
 * @property {(start: number, length: number) => Range | null} placeOf
 *   Where a stretch of the sentence is in the page: `start` is counted like `wordStart`.
 */

/**
 * @typedef {object} SelectedText
 * @property {string} text      The selected text, as the browser gives it: blocks on lines of their own.
 * @property {Range} range      Where the selected text is in the page, kept apart from the selection, which the reader may change.
 * @property {Range} clicked    The selected character the point was on.
 */

/** A word is made of letters and digits; apostrophes and hyphens inside it belong to it. */
const WORD_CHARACTER = /[\p{L}\p{N}'’-]/u;
const JOINER = /['’-]/;
const LATIN_LETTER = /\p{Script=Latin}/u;

/**
 * The shape of a web address or an email address: it starts with a scheme or "www.",
 * has an "@" before a dot, is a name ending in one of the common endings (and perhaps a
 * country after it: "com.au"), or is a name with a dot in it and a path after it.
 */
const ADDRESS = new RegExp('^(?:'
  + '[a-z][a-z0-9+.-]*://\\S+'
  + '|www\\.\\S+'
  + '|[^\\s@]+@[^\\s@]+\\.[^\\s@]+'
  + '|(?:[a-z0-9-]+\\.)+(?:com|org|net|edu|gov|io|co|ir|uk|de|fr|info|app|dev|ai)(?:\\.[a-z]{2})?(?:[/:?#]\\S*)?'
  + '|(?:[a-z0-9-]+\\.)+[a-z]{2,}/\\S*'
  + ')$', 'i');

/** What stands around an address in running text: "(see example.com).", "example.com's". */
const AROUND_AN_ADDRESS = /^[(\[<"'“‘«]+|(?:['’]s)?[)\]>"'”’».,;:!?]*$/g;

/** What an address ends at in running text: a space, or a dash with no spaces around it. */
const ENDS_AN_ADDRESS = /[\s—–]/;

/** Elements whose text is never part of what the reader reads. */
const NOT_READ = new Set(['SCRIPT', 'STYLE', 'NOSCRIPT', 'TEMPLATE', 'TEXTAREA', 'SELECT']);

/** Elements that only style a stretch of a line. One of them, floated and holding one letter, is a drop cap. */
const STYLES_A_STRETCH = new Set(['SPAN', 'B', 'I', 'EM', 'STRONG', 'U', 'FONT', 'BIG', 'SMALL']);
const ONE_LETTER = /^\P{L}*\p{L}$/u;

/** A word in one of these is read with that element's text alone, though it stands in a line of other text. */
const READ_ALONE = 'button, label';

/** A number or a letter raised or lowered beside a word (a footnote number) is not part of the word. */
const RAISED_OR_LOWERED = 'sup, sub';

/**
 * A full stop after one of these does not end a sentence. The browser's sentence
 * splitter breaks after them when a capital letter follows ("Mr. Carter").
 */
const ABBREVIATION_AT_END = /(?:^|[\s(\[“"'‘])(?:Mr|Mrs|Ms|Dr|Prof|St|Sr|Jr|Gen|Col|Lt|Sgt|Rev|Mt|vs|e\.g|i\.e|\p{Lu})\.\s*$/u;

/** How much of the text before and after the sentence goes along as context. */
const CONTEXT_LENGTH = 300;

/** How much of the block's text on each side of the sentence is read to tell its language. */
const PARAGRAPH_LENGTH = 500;

/** A sentence of more words than this is no sentence the segmenter could end: only a part of it is sent. */
const LONGEST_SENTENCE_WORDS = 300;

/** How many words on each side of the pointed word go along when only a part of a sentence is sent. */
const WORDS_ON_EACH_SIDE = 150;

/** How far, in pieces of text, the context is looked for beside a block. */
const CONTEXT_IS_WITHIN_PIECES = 60;

/** How far apart two pieces of one word may be drawn, as a part of the size of their letters: less than a space is wide. */
const ONE_WORD_GAP_EM = 0.2;

/**
 * The word at a point of the window and its sentence, or null when what is exactly
 * there is not a word to look up: empty space, a number, a date, a symbol, a web or
 * email address, or a word without a Latin letter.
 *
 * @param {number} x
 * @param {number} y
 * @returns {PointedWord | null}
 */
function findPointedWord(x, y) {
  const found = wordAt(x, y);
  return found && withSentence(found.block, found.read, found.start, found.word);
}

/**
 * Whether a word to look up is at this point of the window.
 *
 * @param {number} x
 * @param {number} y
 */
function isOnWordToLookUp(x, y) {
  return wordAt(x, y) !== null;
}

/**
 * The word to look up at a point of the window, with the text of its block and where
 * the word starts in it. Null when what is exactly there is not a word to look up.
 *
 * @param {number} x
 * @param {number} y
 */
function wordAt(x, y) {
  const caret = document.caretPositionFromPoint(x, y);
  if (!caret || !(caret.offsetNode instanceof Text)) return null;
  const node = caret.offsetNode;
  const block = blockOfPointed(node);
  /** @type {ReturnType<typeof textOfBlock> | null} */
  let read = null;

  // The caret sits between two characters; the point may be over either of them.
  for (const at of [caret.offset, caret.offset - 1]) {
    if (at < 0 || at >= node.data.length || !WORD_CHARACTER.test(node.data[at])) continue;
    read ??= textOfBlock(block);
    const span = wordAround(read.text, read.indexOf(node, at));
    const place = span && read.placeOf(span.start, span.end - span.start);
    if (!span || !place || !isOver(place, x, y)) continue;
    const word = read.text.slice(span.start, span.end);
    if (!LATIN_LETTER.test(word) || isInAddress(read.text, span)) return null;
    return { block, read, start: span.start, word };
  }
  return null;
}

/**
 * The text the reader has selected, when the point is on it: on a character of the page
 * that is selected. Null when nothing is selected, or the point is elsewhere (beside the
 * selection, or on empty space between its lines).
 *
 * @param {number} x
 * @param {number} y
 * @returns {SelectedText | null}
 */
function selectionAt(x, y) {
  const selection = getSelection();
  if (!selection || selection.isCollapsed || selection.rangeCount === 0) return null;
  const caret = document.caretPositionFromPoint(x, y);
  if (!caret || !(caret.offsetNode instanceof Text)) return null;
  const node = caret.offsetNode;
  const selected = selection.getRangeAt(0);

  // The caret sits between two characters; the point may be over either of them.
  for (const at of [caret.offset, caret.offset - 1]) {
    if (at < 0 || at >= node.length) continue;
    const clicked = document.createRange();
    clicked.setStart(node, at);
    clicked.setEnd(node, at + 1);
    if (isOver(clicked, x, y) && selected.isPointInRange(node, at) && selected.isPointInRange(node, at + 1)) {
      return { text: selection.toString(), range: selected.cloneRange(), clicked };
    }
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
 * Whether a word is a piece of a web address or an email address: what stands between
 * the spaces around it has the shape of one.
 *
 * @param {string} text
 * @param {{ start: number, end: number }} word
 */
function isInAddress(text, word) {
  let { start, end } = word;
  while (start > 0 && !ENDS_AN_ADDRESS.test(text[start - 1])) start--;
  while (end < text.length && !ENDS_AN_ADDRESS.test(text[end])) end++;
  return ADDRESS.test(text.slice(start, end).replace(AROUND_AN_ADDRESS, ''));
}

/**
 * Whether the point is over this stretch of the page as it is drawn. The caret alone is
 * not enough: next to a line, it snaps to the nearest text.
 *
 * @param {Range} place
 * @param {number} x
 * @param {number} y
 */
function isOver(place, x, y) {
  return [...place.getClientRects()].some(
    (box) => x >= box.left - 1 && x <= box.right + 1 && y >= box.top - 1 && y <= box.bottom + 1);
}

/**
 * A word of a block with the sentence it sits in, and a little of the text before and
 * after that sentence.
 *
 * @param {Element} block
 * @param {ReturnType<typeof textOfBlock>} read  The block's text.
 * @param {number} index  Where the word starts in that text.
 * @param {string} word
 * @returns {PointedWord | null}
 */
function withSentence(block, { text, placeOf }, index, word) {
  const parts = sentencesOf(text);
  const at = parts.findIndex((part) => index >= part.start && index < part.end);
  if (at < 0) return null;

  const raw = text.slice(parts[at].start, parts[at].end);
  const lead = raw.length - raw.trimStart().length;
  // The sentence before and the one after: in this block, or in the text next to it.
  const before = at > 0 ? sentenceIn(text, parts[at - 1]) : sentenceBeside(block, 'before');
  const after = at + 1 < parts.length ? sentenceIn(text, parts[at + 1]) : sentenceBeside(block, 'after');
  const whole = raw.trim();
  const part = partToSend(whole, index - (parts[at].start + lead));
  const sentenceStart = parts[at].start + lead + part.start;
  const sentence = whole.slice(part.start, part.end);
  return {
    word,
    wordStart: index - sentenceStart,
    sentence,
    before: before.slice(-CONTEXT_LENGTH),
    after: after.slice(0, CONTEXT_LENGTH),
    paragraph: text.slice(Math.max(0, sentenceStart - PARAGRAPH_LENGTH), sentenceStart + sentence.length + PARAGRAPH_LENGTH),
    block,
    placeOf: (start, length) =>
      start >= 0 && length > 0 && start + length <= sentence.length ? placeOf(sentenceStart + start, length) : null,
  };
}

/**
 * The part of a sentence that is sent: all of it; or, when no sentence end was found
 * within about 300 words, about 150 words on each side of the pointed word.
 *
 * @param {string} sentence
 * @param {number} wordAt  Where the pointed word starts in it.
 */
function partToSend(sentence, wordAt) {
  const words = [...sentence.matchAll(/\S+/g)];
  if (words.length <= LONGEST_SENTENCE_WORDS) return { start: 0, end: sentence.length };
  const pointed = words.findLastIndex((word) => word.index <= wordAt);
  const first = words[Math.max(0, pointed - WORDS_ON_EACH_SIDE)];
  const last = words[Math.min(words.length - 1, pointed + WORDS_ON_EACH_SIDE)];
  return { start: first.index, end: last.index + last[0].length };
}

/**
 * The sentence the reader sees next to a block: the last one of the text before it, or
 * the first one of the text after it. "" when no text is near.
 *
 * @param {Element} block
 * @param {'before' | 'after'} side
 */
function sentenceBeside(block, side) {
  const walker = walkerOverWhatIsRead(document.body);
  // From the block's own edge on that side, outwards.
  /** @type {Node} */
  let edge = block;
  if (side === 'after') while (edge.lastChild) edge = edge.lastChild;
  walker.currentNode = edge;
  const step = side === 'before' ? () => walker.previousNode() : () => walker.nextNode();

  // The pieces of the nearest block of text the reader sees, nearest first: as many as
  // the context can hold, and no further than its line.
  /** @type {Text[]} */
  const pieces = [];
  /** @type {Element | null} */
  let owner = null;
  let length = 0;
  for (let node = step(), looked = 0; node && looked < CONTEXT_IS_WITHIN_PIECES && length < CONTEXT_LENGTH; node = step()) {
    if (node instanceof Element) {
      if (node.tagName === 'BR' && owner) break;
      continue;
    }
    if (!(node instanceof Text)) continue;
    const blank = !node.data.trim();
    if (blank && !owner) continue;
    if (!blank) {
      looked++;
      if (!isSeen(node) || !isOnThePage(node)) continue;
    }
    const itsBlock = blockOf(node);
    if (owner && itsBlock !== owner) break;
    owner = itsBlock;
    pieces.push(node);
    length += node.data.length;
  }
  if (side === 'before') pieces.reverse();

  let text = '';
  pieces.forEach((piece, i) => {
    if (i > 0 && standsApart(text.at(-1) ?? '', pieces[i - 1], piece)) text += ' ';
    text += piece.data;
  });
  text = text.replace(/\s+/g, ' ');
  const sentences = sentencesOf(text).map((part) => sentenceIn(text, part)).filter(Boolean);
  return (side === 'before' ? sentences.at(-1) : sentences[0]) ?? '';
}

/**
 * One sentence of a text, without the spaces around it.
 *
 * @param {string} text
 * @param {{ start: number, end: number }} part
 */
function sentenceIn(text, part) {
  return text.slice(part.start, part.end).trim();
}

/**
 * Walks the elements and the pieces of text under `root` that are part of what is read
 * there: not scripts, styles and boxes the reader types in, and nothing the page does
 * not draw at all.
 *
 * @param {Element} root
 */
function walkerOverWhatIsRead(root) {
  return document.createTreeWalker(root, NodeFilter.SHOW_TEXT | NodeFilter.SHOW_ELEMENT, {
    acceptNode: (node) =>
      node instanceof Element && (NOT_READ.has(node.tagName) || getComputedStyle(node).display === 'none')
        ? NodeFilter.FILTER_REJECT
        : NodeFilter.FILTER_ACCEPT,
  });
}

/**
 * Whether the page shows a piece of text it draws: it is not hidden in its place.
 *
 * @param {Text} node
 */
function isSeen(node) {
  return node.parentElement !== null && getComputedStyle(node.parentElement).visibility === 'visible';
}

/**
 * Whether a piece of text is drawn where a reader can get to it: not off the page's
 * left or top edge, and not in a box a pixel wide, as text kept for screen readers is.
 *
 * @param {Text} node
 */
function isOnThePage(node) {
  const box = node.parentElement?.getBoundingClientRect();
  return box !== undefined && box.width > 1 && box.height > 1 && box.right + scrollX > 0 && box.bottom + scrollY > 0;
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

/**
 * The block of the piece of text the reader pointed at. A word in a button or a label
 * is read with that button's or label's text alone; for the text around it, a button or
 * a label is a stretch of its line like any other.
 *
 * @param {Text} node
 */
function blockOfPointed(node) {
  const block = blockOf(node);
  const alone = node.parentElement?.closest(READ_ALONE);
  return alone && block.contains(alone) ? alone : block;
}

/**
 * Whether an element is a stretch of the line it stands in, not a block of its own.
 *
 * @param {Element} element
 */
function isInline(element) {
  const style = getComputedStyle(element);
  return style.display.startsWith('inline') || style.display === 'contents' || style.display.startsWith('ruby')
    || isDropCap(element, style);
}

/**
 * Whether an element is a drop cap: one letter, floated. It is drawn as a block and
 * read as the start of its line.
 *
 * @param {Element} element
 * @param {CSSStyleDeclaration} [style]
 */
function isDropCap(element, style = getComputedStyle(element)) {
  return STYLES_A_STRETCH.has(element.tagName) && style.float !== 'none' && ONE_LETTER.test((element.textContent ?? '').trim());
}

/**
 * Whether a piece of text that follows another is a thing of its own beside it, though
 * the page's source has no space between the two.
 *
 * @param {string} lastCharacter  The last character of what was read so far; it came from `before`.
 * @param {Text} before
 * @param {Text} node
 */
function standsApart(lastCharacter, before, node) {
  return WORD_CHARACTER.test(lastCharacter) && WORD_CHARACTER.test(node.data[0] ?? '') && !isReadAsOnePiece(before, node);
}

/**
 * Whether two pieces of text that follow each other with no space between them are read
 * as one piece ("un" in bold and "believable" after it), not as two things that only
 * stand side by side (two menu items, an icon and its label, a word and its footnote
 * number). They are one piece when they are drawn closer than a space is wide. A drop
 * cap is drawn apart from the rest of its word and still belongs to it.
 *
 * @param {Text} first
 * @param {Text} second
 */
function isReadAsOnePiece(first, second) {
  const raised = (/** @type {Text} */ node) => node.parentElement?.closest(RAISED_OR_LOWERED) ?? null;
  if (raised(first) !== raised(second)) return false;
  for (let element = first.parentElement; element && !element.contains(second); element = element.parentElement) {
    if (isDropCap(element)) return true;
  }

  const lastOfFirst = document.createRange();
  lastOfFirst.setStart(first, first.length - 1);
  lastOfFirst.setEnd(first, first.length);
  const firstOfSecond = document.createRange();
  firstOfSecond.setStart(second, 0);
  firstOfSecond.setEnd(second, 1);
  const [left, right] = [lastOfFirst.getBoundingClientRect(), firstOfSecond.getBoundingClientRect()];
  const onOneLine = Math.min(left.bottom, right.bottom) > Math.max(left.top, right.top);
  const letterSize = parseFloat(getComputedStyle(first.parentElement ?? document.body).fontSize);
  return onOneLine && Math.abs(right.left - left.right) <= ONE_WORD_GAP_EM * letterSize;
}

/**
 * The text of a block as the reader sees it: runs of spaces and line ends in the page's
 * source become one space, a line break or an inner block becomes a line end, two
 * things that stand side by side with no space in the source get one between them, and
 * text the page hides is left out. Each character remembers where in the page it came from.
 *
 * @param {Element} block
 */
function textOfBlock(block) {
  /** @type {string[]} */
  const out = [];
  // Where each character of `out` came from. A line end, or a space between two things side by side, comes from no character of the page.
  /** @type {(Text | null)[]} */
  const nodes = [];
  /** @type {number[]} */
  const offsets = [];
  const put = (/** @type {string} */ c, /** @type {Text | null} */ node, /** @type {number} */ offset) => {
    out.push(c);
    nodes.push(node);
    offsets.push(offset);
  };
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

  const walker = walkerOverWhatIsRead(block);
  for (let node = walker.nextNode(); node; node = walker.nextNode()) {
    if (node instanceof Element) {
      if (node.tagName === 'BR') lineEnd();
      continue;
    }
    if (!(node instanceof Text) || !node.parentElement || !isSeen(node)) continue;

    // Text of an inner block, and the text after it, is not the same paragraph.
    let owner = owners.get(node.parentElement);
    if (!owner) owners.set(node.parentElement, owner = blockOf(node));
    if (owner !== lastOwner) lineEnd();
    lastOwner = owner;

    const data = node.data;
    // A word character right after one of the piece before: one word, or two things side by side?
    const before = nodes.at(-1);
    if (before && standsApart(out.at(-1) ?? '', before, node)) put(' ', null, 0);
    for (let i = 0; i < data.length; i++) {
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
    /**
     * Where a character of the page landed in the text, or -1 when it didn't (a space
     * that was joined with the one before it).
     *
     * @param {Text} node
     * @param {number} offset
     */
    indexOf(node, offset) {
      return nodes.findIndex((from, i) => from === node && offsets[i] === offset);
    },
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
