// @ts-check
// Tells whether the reader is reading light text on dark, or dark text on light.

/** @typedef {'light' | 'dark'} Look */

/** @type {OffscreenCanvasRenderingContext2D | null} */
let colourReader = null;

/**
 * The look of the page where this element's text is: dark when the text is lighter than
 * what is behind it. The panel and the highlight take the same look.
 *
 * It goes by what is drawn, not by what the PC is set to: a page can be dark on a PC set
 * to light, and the other way round.
 *
 * @param {Element} element
 * @returns {Look}
 */
function lookAround(element) {
  const text = luminanceOf(channelsOf(getComputedStyle(element).color));
  /** @type {Element | null} */
  let behind = element;
  for (; behind; behind = behind.parentElement) {
    const background = channelsOf(getComputedStyle(behind).backgroundColor);
    // A see-through background shows what is further behind.
    if (background.alpha >= 0.5) return text > luminanceOf(background) ? 'dark' : 'light';
  }
  // Nothing painted behind the text (or only a picture): light text is read on dark.
  return text > 0.5 ? 'dark' : 'light';
}

/**
 * A colour as red, green, blue (0 to 255) and alpha (0 to 1), whatever way the page wrote it.
 * The browser itself reads the colour, by painting one dot with it.
 *
 * @param {string} colour
 */
function channelsOf(colour) {
  colourReader ??= new OffscreenCanvas(1, 1).getContext('2d', { willReadFrequently: true });
  if (!colourReader) return { red: 0, green: 0, blue: 0, alpha: 0 };
  colourReader.clearRect(0, 0, 1, 1);
  colourReader.fillStyle = '#000';
  colourReader.fillStyle = colour;   // a colour it can't read leaves black
  colourReader.fillRect(0, 0, 1, 1);
  const [red, green, blue, alpha] = colourReader.getImageData(0, 0, 1, 1).data;
  return { red, green, blue, alpha: alpha / 255 };
}

/**
 * How light a colour is to the eye, from 0 (black) to 1 (white).
 *
 * @param {{ red: number, green: number, blue: number }} colour
 */
function luminanceOf({ red, green, blue }) {
  const linear = (/** @type {number} */ part) => {
    const share = part / 255;
    return share <= 0.04045 ? share / 12.92 : ((share + 0.055) / 1.055) ** 2.4;
  };
  return 0.2126 * linear(red) + 0.7152 * linear(green) + 0.0722 * linear(blue);
}
