// @ts-check
// An Explanation in the panel as its reply arrives, and the replies to its two links: More,
// and «این معنی نیست؟» (Another meaning). The same on the pages, where the background script
// passes the replies on (main.js), and in the Windows reading apps, where the tray app sends
// them to its panel's page (windows-panel.js, in the tray app, which loads this file too).
// How a reply gets here, and how a link asks for one, is the caller's.

/** The label of the one line that answers Another meaning when the sentence allows no other reading. */
const NO_OTHER_READING = 'NO OTHER READING';

/** The label of the one line that answers Explain when the text isn't English, or is no language at all. */
const NO_EXPLANATION = 'NO EXPLANATION';

/**
 * The reader's sentence, where the Expression is lit up as the answer says where it is: in
 * the page itself, or, in the reading apps, by the tray app over the words it read off the screen.
 * @typedef {{ text: string, lightUp: (spans: [number, number][]) => void, lit: () => [number, number][] }} LitSentence
 */

/**
 * What shows the reply to a link: each of its events up to and with its end, or, once, why
 * no whole answer came in place of an end.
 * @typedef {{ onEvent: (event: any) => void, onNoAnswer: (kind: string) => void }} LinkReplyView
 */

/**
 * What the caller of an Explanation (the pages, or the reading apps' panel) does beside
 * the panel while it is on show.
 * @typedef {object} ExplanationCaller
 * @property {() => number} since  How long since the reader clicked, in milliseconds.
 * @property {(language: unknown) => void} speak  Called with the language the start of the reply gives.
 * @property {LitSentence | null} sentence  Where the Expression is lit up as the answer says; null where nothing is.
 * @property {(what: 'more' | 'another-meaning', lookupId: string, view: LinkReplyView) => void} ask
 *   Asks for what a link asks for, by the id the answer's end gave, and shows its reply in the view given.
 * @property {(what: 'more' | 'another-meaning') => boolean} stopAsking
 *   Stops waiting for a link's reply; false when none was on its way.
 * @property {(timing: { lookupId: string, firstWordsMs: number, firstViewMs: number }) => void} sendTiming
 *   Sends how long the reader waited for a saved Lookup that was no repeat.
 */

/**
 * Shows an Explanation in a panel event by event as its reply arrives, and, once it has ended,
 * its links and what they bring. Gives back what reads the reply's events: start, line,
 * restart, end, and a notice in place of an answer.
 *
 * @param {ReturnType<typeof openPanel>} panel
 * @param {ExplanationCaller} caller
 * @returns {(event: any) => void}
 */
function explanationIn(panel, caller) {
  const { sentence } = caller;
  let repeat = false;
  /** Whether the reply has said that the text can't be explained: what follows that line is no answer. */
  let saidNoExplanation = false;
  /** When the first words were put on screen. @type {number | null} */
  let firstWordsMs = null;

  /**
   * Puts a line of an Explanation into the panel, and lights up the Expression in the page
   * when the line says where it is.
   * @param {{ label: string, text: string, shown?: string, spans?: unknown }} line
   */
  const showExplanationLine = (line) => {
    showLine(panel, line);
    if (line.label === 'HIGHLIGHT' && sentence) sentence.lightUp(spansIn(line.spans, sentence.text));
  };

  /**
   * Shows how an Explanation ended. A saved one gets the saved line and the two links; a
   * name, which is not saved, gets only «این معنی نیست؟». What the links ask for is asked
   * by the id the end gives.
   * @param {{ saved?: boolean, lookupId?: unknown }} end
   */
  const showEnd = ({ saved, lookupId }) => {
    if (saved) panel.showSaved();
    if (typeof lookupId !== 'string') return;
    if (saved) panel.offerMore(() => askForMore(lookupId));
    panel.offerAnotherMeaning(() => askForAnotherMeaning(lookupId));
  };

  /**
   * Asks for More, and shows it under the meaning as it arrives.
   * @param {string} lookupId
   */
  const askForMore = (lookupId) => caller.ask('more', lookupId, {
    onEvent: (event) => {
      if (event.type === 'line') showLine(panel, event);
      else if (event.type === 'restart') panel.moreStartsOver();
    },
    onNoAnswer: (kind) => panel.moreFailed(kind),
  });

  /**
   * Asks for another meaning: the reader says the answer on show is not it. The new
   * Explanation takes its place, line by line as it arrives, in the panel and in the page.
   * When none comes, or the sentence allows no other reading, the answer the reader asked
   * about is on show again, with one line saying so.
   * @param {string} lookupId
   */
  const askForAnotherMeaning = (lookupId) => {
    // An Example still on its way is of the meaning the reader has just rejected.
    if (caller.stopAsking('more')) panel.dropMore();

    const litBefore = sentence?.lit() ?? [];
    /** Whether the new Explanation has taken the place of the answer the reader asked about. */
    let replaced = false;
    /** Whether the reply has said that the sentence allows no other reading: what follows that line is no answer. */
    let saidNoOtherReading = false;
    const backToTheAnswerBefore = () => {
      if (replaced) sentence?.lightUp(litBefore);
      replaced = false;
    };

    caller.ask('another-meaning', lookupId, {
      onEvent: (event) => {
        if (event.type === 'line' && event.label === NO_OTHER_READING) {
          saidNoOtherReading = true;
          panel.noOtherMeaning(event.text);
          backToTheAnswerBefore();
        } else if (event.type === 'line' && !saidNoOtherReading) {
          if (!replaced) {
            replaced = true;
            panel.anotherMeaningStarts();
            sentence?.lightUp([]);
          }
          showExplanationLine(event);
        } else if (event.type === 'restart') {
          // The model wrote its answer a second time; the later one is the one that counts.
          saidNoOtherReading = false;
          if (!replaced) return;
          panel.startOver();
          sentence?.lightUp([]);
        } else if (event.type === 'end' && replaced) {
          panel.anotherMeaningIsWhole();
          showEnd(event);
        }
      },
      onNoAnswer: (kind) => {
        panel.anotherMeaningFailed(kind);
        backToTheAnswerBefore();
      },
    });
  };

  return (event) => {
    if (!event || typeof event !== 'object') return;
    if (event.type === 'start') {
      repeat = event.repeat === true;
      caller.speak(event.language);
    } else if (event.type === 'line') {
      firstWordsMs ??= caller.since();
      panel.host.dataset.firstWordsMs = String(firstWordsMs);
      if (event.label === NO_EXPLANATION) {
        saidNoExplanation = true;
        sentence?.lightUp([]);
        panel.noExplanation(event.text);
      } else if (!saidNoExplanation) {
        showExplanationLine(event);
      }
    } else if (event.type === 'restart') {
      // The model wrote its answer a second time; the later one is the one that counts.
      saidNoExplanation = false;
      panel.startOver();
      sentence?.lightUp([]);
    } else if (event.type === 'end') {
      const firstViewMs = caller.since();
      panel.host.dataset.allMs = String(firstViewMs);
      if (!saidNoExplanation) showEnd(event);
      // A repeat was no wait for the model, so it says nothing about speed.
      if (event.saved && typeof event.lookupId === 'string' && !repeat && firstWordsMs !== null) {
        caller.sendTiming({ lookupId: event.lookupId, firstWordsMs, firstViewMs });
      }
    } else if (event.type === 'notice' && typeof event.kind === 'string') {
      sentence?.lightUp([]);
      panel.showNotice(event.kind);
    }
  };
}

/**
 * Puts a labelled line of a reply into the panel, with the places an Example marks.
 *
 * @param {ReturnType<typeof openPanel>} panel
 * @param {{ label: string, text: string, shown?: string, spans?: unknown }} line
 */
function showLine(panel, { label, text, shown, spans }) {
  panel.addLine(label, text, { shown, marks: label === 'EXAMPLE' ? spansIn(spans, text) : [] });
}

/**
 * The places the tray app named in a text (the reader's sentence, or an Example), as
 * [start, length] in the order they stand, without any that can't be a stretch of it.
 *
 * @param {unknown} given
 * @param {string} text
 * @returns {[number, number][]}
 */
function spansIn(given, text) {
  if (!Array.isArray(given)) return [];
  /** @type {[number, number][]} */
  const spans = [];
  for (const span of given) {
    if (!Array.isArray(span)) continue;
    const [start, length] = span;
    if (Number.isInteger(start) && Number.isInteger(length) && start >= 0 && length > 0 && start + length <= text.length) {
      spans.push([start, length]);
    }
  }
  return spans.sort((a, b) => a[0] - b[0]);
}
