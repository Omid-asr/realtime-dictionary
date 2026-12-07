// @ts-check
// Where the panel opens. Once the reader has dragged it, where they left the last one (the
// tray app keeps that place with its settings, in content/settings.js). Until then, and
// after "Put the panel back", it finds its own place where it doesn't cover the paragraph
// being read: by the right edge of the window when that misses the paragraph's column,
// otherwise by the left edge, otherwise (text across the whole window) as a card just
// below or above the sentence. For a Translation, the selected text is the sentence.

/** How far the panel keeps from the window's edges, and from the text it must not cover. */
const PANEL_GAP_PX = 16;

/**
 * The room below the sentence that is enough for a card, even when there is more above:
 * about a whole answer with its More. With less below, the card goes where there is more.
 */
const CARD_ROOM_PX = 360;

/**
 * The room a card needs beside the sentence. A sentence that leaves less both above and
 * below it is almost as tall as the window: the card then keeps clear of the clicked word's
 * line instead, and covers some of the sentence.
 */
const CARD_ROOM_BY_SENTENCE_PX = 160;

/** A card is never squeezed shorter than this, too small to read: in a window that small, it covers some of the text. */
const CARD_LEAST_ROOM_PX = 80;

/**
 * Where a panel the reader hasn't dragged opens when the text runs across the whole window:
 * a card with its left edge at `left`, just below the sentence and growing down from `top`,
 * or just above it and growing up from `bottom`; no taller than `room`. All are counted
 * from the window's left or top edge.
 * @typedef {{ left: number, room: number } & ({ top: number } | { bottom: number })} CardPlace
 */

/**
 * A box in the window, counted from its left and top edges.
 * @typedef {{ left: number, right: number, top: number, bottom: number }} Box
 */

/**
 * Where the clicked word is in the window, and the sentence and the paragraph's column
 * around it.
 * @typedef {{ column: Box, sentence: Box, word: Box }} ClickedPlace
 */

/**
 * Where the pointed word, its sentence and its paragraph are in the window now.
 *
 * @param {PointedWord} pointed
 * @returns {ClickedPlace}
 */
function clickedPlace(pointed) {
  const column = pointed.block.getBoundingClientRect();
  const sentence = pointed.placeOf(0, pointed.sentence.length)?.getBoundingClientRect() ?? column;
  const word = pointed.placeOf(pointed.wordStart, pointed.word.length)?.getBoundingClientRect() ?? sentence;
  return { column: boxOf(column), sentence: boxOf(sentence), word: boxOf(word) };
}

/**
 * Where the text selected for a Translation is in the window now, as a Lookup's place: all
 * of it stands for the sentence, so the panel keeps clear of the text being translated; the
 * character clicked stands for the word; the blocks it begins and ends in, with all of it,
 * stand for the column.
 *
 * @param {SelectedText} selection
 * @returns {ClickedPlace}
 */
function selectedPlace({ range, clicked }) {
  const sentence = boxOf(range.getBoundingClientRect());
  const word = clicked.getClientRects().length > 0 ? boxOf(clicked.getBoundingClientRect()) : sentence;
  /** The block a container of the selection's edge is, or is in. @param {Node} node */
  const blockAround = (node) => node instanceof Element && !isInline(node) ? node : blockOf(node);
  const column = [range.startContainer, range.endContainer]
    .map((edge) => boxOf(blockAround(edge).getBoundingClientRect()))
    .reduce((all, block) => ({
      left: Math.min(all.left, block.left), right: Math.max(all.right, block.right),
      top: Math.min(all.top, block.top), bottom: Math.max(all.bottom, block.bottom),
    }), sentence);
  return { column, sentence, word };
}

/**
 * A box of the window as the panel's place is found with it.
 *
 * @param {DOMRect} rect
 * @returns {Box}
 */
function boxOf({ left, right, top, bottom }) {
  return { left, right, top, bottom };
}

/**
 * Where a panel the reader hasn't dragged opens: by the right edge when it misses the
 * column of the paragraph clicked in, otherwise by the left edge, otherwise as a card by
 * the sentence, below it when there is room enough there or more room than above it, and
 * under the word as far as the window allows.
 *
 * @param {number} width  The panel's width as drawn: it follows the text size.
 * @param {ClickedPlace} clicked
 * @param {{ width: number, height: number }} drawn  The part of the window the page is drawn in.
 * @returns {PanelPosition | CardPlace}
 */
function placePanel(width, { column, sentence, word }, drawn) {
  if (drawn.width - PANEL_GAP_PX - width - PANEL_GAP_PX >= column.right) return { side: 'right', inset: PANEL_GAP_PX, top: PANEL_GAP_PX };
  if (PANEL_GAP_PX + width + PANEL_GAP_PX <= column.left) return { side: 'left', inset: PANEL_GAP_PX, top: PANEL_GAP_PX };
  const underWord = (word.left + word.right) / 2 - width / 2;
  const left = Math.max(PANEL_GAP_PX, Math.min(underWord, drawn.width - PANEL_GAP_PX - width));
  /** @param {Box} text  What the card keeps clear of. */
  const roomBeside = ({ top, bottom }) => ({
    below: drawn.height - PANEL_GAP_PX - (bottom + PANEL_GAP_PX),
    above: top - PANEL_GAP_PX - PANEL_GAP_PX,
  });
  const besideSentence = roomBeside(sentence);
  const clear = Math.max(besideSentence.below, besideSentence.above) >= CARD_ROOM_BY_SENTENCE_PX ? sentence : word;
  const { below, above } = clear === sentence ? besideSentence : roomBeside(word);
  if (below >= CARD_ROOM_PX || below >= above) {
    return { left, top: clear.bottom + PANEL_GAP_PX, room: Math.max(below, CARD_LEAST_ROOM_PX) };
  }
  return { left, bottom: clear.top - PANEL_GAP_PX, room: Math.max(above, CARD_LEAST_ROOM_PX) };
}

/**
 * Where a panel of a size is drawn for where it is wanted, counted from the window's left
 * and top edges: moved as little as it takes to keep all of it inside the window. In a
 * window too small for it, its top and its right end (where the close button is) are the
 * parts that stay in sight.
 *
 * @param {PanelPosition | CardPlace} wanted
 * @param {{ width: number, height: number }} size
 * @param {{ width: number, height: number }} drawn  The part of the window the page is drawn in.
 * @returns {{ left: number, top: number }}
 */
function drawnAt(wanted, { width, height }, drawn) {
  const [left, top] = 'side' in wanted
    ? [wanted.side === 'left' ? wanted.inset : drawn.width - wanted.inset - width, wanted.top]
    : [wanted.left, 'top' in wanted ? wanted.top : wanted.bottom - height];   // a card above the sentence grows up
  return {
    left: Math.min(Math.max(0, left), drawn.width - width),
    top: Math.max(0, Math.min(top, drawn.height - height)),
  };
}
