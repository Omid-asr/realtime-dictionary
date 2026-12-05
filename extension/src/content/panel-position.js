// @ts-check
// Remembers where the reader left the panel. The browser keeps it for the extension, so
// the next panel opens there on every page, and after the browser is closed and opened
// again.

const PANEL_POSITION_KEY = 'panelPosition';

/** Where the reader left the panel; null until it has been dragged once. @type {PanelPosition | null} */
let panelPosition = null;

/**
 * What was kept, if it is a position.
 *
 * @param {unknown} kept
 * @returns {PanelPosition | null}
 */
function asPanelPosition(kept) {
  if (!kept || typeof kept !== 'object') return null;
  const { side, inset, top } = /** @type {Record<string, unknown>} */ (kept);
  if (side !== 'left' && side !== 'right') return null;
  if (typeof inset !== 'number' || typeof top !== 'number' || !Number.isFinite(inset) || !Number.isFinite(top)) return null;
  return { side, inset, top };
}

/**
 * Keeps where the reader left the panel, for this page and every other.
 *
 * @param {PanelPosition} position
 */
function rememberPanelPosition(position) {
  panelPosition = position;
  try {
    chrome.storage.local.set({ [PANEL_POSITION_KEY]: position }).catch(() => {});
  } catch {
    // The extension was reloaded or removed; this page's copy can no longer reach it.
    // The panel on this page still opens where it was left.
  }
}

chrome.storage.local.get(PANEL_POSITION_KEY).then((kept) => {
  panelPosition ??= asPanelPosition(kept[PANEL_POSITION_KEY]);
}).catch(() => {});

// The reader dragged the panel on another page.
chrome.storage.onChanged.addListener((changes, area) => {
  if (area === 'local' && PANEL_POSITION_KEY in changes) panelPosition = asPanelPosition(changes[PANEL_POSITION_KEY].newValue);
});
