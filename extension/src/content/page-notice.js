// @ts-check
// A short notice at the top of the window, such as «حالت دیکشنری روشن شد» (Dictionary Mode
// is on), that goes away by itself. It is in the Explanation Language, and reads the way
// that language does. Like the panel, it lives in its own isolated container; it never
// takes the focus and lets the mouse through to the page under it.

const PAGE_NOTICE_ID = 'realtime-dictionary-notice';

/** How long a notice stays, in milliseconds. */
const PAGE_NOTICE_MS = 1800;

const PAGE_NOTICE_STYLES = `
  .notice {
    position: fixed; top: 14px; left: 50%; transform: translateX(-50%);
    direction: rtl; font: 500 14px/1.6 "${PERSIAN_FONT}", Tahoma, sans-serif;
    color: #fff; background: rgba(32, 36, 43, .94); border-radius: 999px; padding: 6px 18px;
    box-shadow: 0 4px 16px rgba(0, 0, 0, .25); white-space: nowrap;
    animation: arrive .15s ease-out;
  }
  .notice:lang(en) { direction: ltr; font-family: "Segoe UI", system-ui, sans-serif; }
  @keyframes arrive { from { opacity: 0; transform: translate(-50%, -6px); } }
  @media (prefers-reduced-motion: reduce) {
    .notice { animation: none; }
  }
`;

/** The notice on show, and when it goes. @type {{ host: HTMLElement, timer: number } | null} */
let pageNotice = null;

/**
 * Shows a notice in place of one on show, for a moment.
 *
 * @param {string} text
 * @param {ExplanationLanguage} language  The language the text is in.
 */
function showPageNotice(text, language) {
  hidePageNotice();
  if (language === 'Persian') loadPersianFont();

  const host = document.createElement('div');
  host.id = PAGE_NOTICE_ID;
  // Set on the element itself and marked important, so no rule of the page can move or hide it.
  host.style.cssText = 'all: initial !important; position: fixed !important; z-index: 2147483647 !important;'
    + ' display: block !important; pointer-events: none !important;';
  const root = host.attachShadow({ mode: 'open' });
  const styles = new CSSStyleSheet();
  styles.replaceSync(PAGE_NOTICE_STYLES);
  root.adoptedStyleSheets = [styles];

  const notice = document.createElement('div');
  notice.className = 'notice';
  notice.lang = language === 'English' ? 'en' : 'fa';
  notice.setAttribute('role', 'status');
  notice.textContent = text;
  root.append(notice);
  document.documentElement.append(host);

  pageNotice = { host, timer: window.setTimeout(hidePageNotice, PAGE_NOTICE_MS) };
}

function hidePageNotice() {
  if (!pageNotice) return;
  clearTimeout(pageNotice.timer);
  pageNotice.host.remove();
  pageNotice = null;
}
