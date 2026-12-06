// The main window's Models section: the Anthropic key, each other company connected with its
// key and the models added from it, and "Add a model", which connects a company by its key,
// lists its models, and gives one its Trial (one Explanation) before it is added. Keys go to
// the tray app and never come back: the page only learns whether one is entered, and its
// last four characters. Loaded after notebook.js and before main-window.js.
"use strict";

/**
 * @typedef {{ entered: boolean, endsWith: string | null, rejected: boolean }} KeyStatus
 * @typedef {{ input: number, output: number, cachedInput: number | null, from: string }} Price
 * @typedef {{ choice: string, id: string, name: string, price: Price }} AddedModel
 * @typedef {{ id: string, kind: string, name: string, address: string | null, key: KeyStatus, models: AddedModel[] }} Company
 * @typedef {{ id: string, name: string, price: Price | null }} OfferedModel
 * @typedef {{ added: boolean, choice: string | null, problem: string | null, sentence: string,
 *   lines: { label: string, text: string }[], kind: string | null, totalMs: number | null, costNanoUsd: number | null }} Trial
 * @typedef {{ key: KeyStatus, model: string, models: { id: string, name: string, company: string }[],
 *   companies: Company[], companyKinds: { id: string, name: string }[] }} ModelSettings
 */

/** The company of Claude's models, as the app names it. */
const CLAUDE_COMPANY = "Anthropic";

/** Whether the model chosen now is one of Claude's: then the Anthropic key is the one that matters. */
function claudeIsChosen(/** @type {ModelSettings} */ settings) {
  return settings.models.find(model => model.id === settings.model)?.company === CLAUDE_COMPANY;
}

/** A key's state, as its row shows it: not entered, refused, or entered and how it ends. */
function showKeyState(/** @type {HTMLElement} */ shown, /** @type {KeyStatus} */ key) {
  const { entered, endsWith, rejected } = key;
  shown.textContent = !entered ? t("وارد نشده") : rejected ? t("✕ پذیرفته نشد") : t("✓ وارد شده، پایانش ");
  shown.classList.toggle("bad", !entered || rejected);
  if (entered) shown.append(rejected ? " " : "", element("bdi", "", `…${endsWith}`));
}

const modelsSection = (() => {
  /** What went wrong with another company, as the app names it, in plain words. */
  const PROBLEMS = {
    "key-rejected": t("این شرکت کلید را قبول نکرد. کلید درست را از حساب‌تان در سایت همان شرکت بردارید."),
    "key-missing": t("کلید این شرکت روی این کامپیوتر پیدا نشد. کلید را دوباره وارد کنید."),
    "no-credit": t("حساب شما در این شرکت اعتبار ندارد. اول در سایت همان شرکت اعتبار بخرید."),
    "not-found": t("این شرکت چنین مدلی ندارد، یا در این نشانی رابطی پیدا نشد."),
    unreachable: t("به این شرکت وصل نشد. اینترنت و نشانی را ببینید."),
    busy: t("این شرکت الان جواب نمی‌دهد یا درخواست‌ها زیاد بوده. کمی بعد دوباره امتحان کنید."),
    "no-answer": t("مدل جواب داد، ولی نه به شکلی که دیکشنری لازم دارد. این مدل به کار دیکشنری نمی‌آید."),
    "no-price": t("قیمت این مدل را بنویسید. بی‌قیمت نمی‌شود هزینه را نگه داشت."),
    "month-limit": t("هزینه‌ی این ماه به {stop} دلار رسیده است. تا اول ماه بعد امتحان هم انجام نمی‌شود.", { stop: STOP_AT }),
    "name-taken": t("شرکت دیگری همین نام را دارد. نام دیگری بنویسید."),
  };
  const NOT_DONE = t("انجام نشد. دوباره امتحان کنید.");
  const problemText = (/** @type {string} */ problem) => PROBLEMS[problem] ?? NOT_DONE;

  /** The kind of company the reader names and addresses: any with an OpenAI-style API. */
  const OTHER = "other";

  /** The most the reader can type as a price per million tokens, as the tray app allows. */
  const MOST_PRICE = 1000;

  /** A list longer than this gets a box to search it. */
  const SEARCHED_FROM = 8;

  /** The code of «۰»: a Persian digit less this is its value. */
  const PERSIAN_ZERO = 0x06f0;

  /** @type {ModelSettings | null} */
  let shown = null;

  /**
   * @typedef {{ step: "trial", companyId: string, model: OfferedModel, back: OfferedModel[], result: Trial | null }} TrialStep
   * The trial of a model picked from the list ("back" is the list, for "Try another model");
   * its result once it came.
   */

  /**
   * "Add a model" as far as the reader got; null while it is closed. "key" also gives a
   * company connected before a new key (changing: true closes it once the key is saved).
   * @type {{ step: "company" }
   *   | { step: "key", kind: string, companyId: string | null, changing: boolean }
   *   | { step: "model", companyId: string, models: OfferedModel[] | null, problem: string | null }
   *   | TrialStep
   *   | null}
   */
  let adding = null;

  const box = byId("adding");
  const addButton = /** @type {HTMLButtonElement} */ (byId("add-model"));

  /** The section as the settings now are: the Anthropic key, the companies, and "Add a model" if it is open. */
  function render(/** @type {ModelSettings} */ settings) {
    shown = settings;
    showKeyState(byId("key-state"), settings.key);
    byId("key-change").textContent = settings.key.entered ? t("تغییر") : t("وارد کردن");
    showCompanies();
    // A company removed while "Add a model" was on it.
    if (adding && "companyId" in adding && adding.companyId && !companyOf(adding.companyId)) close();
  }

  /** The companies drawn now, to draw them again only when they changed: the keyboard stays where it was. @type {string | null} */
  let companiesShown = null;

  function showCompanies() {
    if (!shown) return;
    const now = JSON.stringify(shown.companies);
    if (now === companiesShown) return;
    companiesShown = now;
    byId("companies").replaceChildren(...shown.companies.map(companyRows));
  }

  /** A company's key row, a row for each model added from it, and the way to add another. */
  function companyRows(/** @type {Company} */ company) {
    const rows = element("div", "company");
    rows.dataset.company = company.id;
    const label = element("div", "lbl");
    const title = element("b");
    title.append(...withName("کلید حساب {name}", company.name));
    label.append(title);
    if (company.address) {
      const address = element("p", "hint");
      address.append(element("bdi", "", company.address));
      label.append(address);
    }
    const state = element("span", "locked");
    showKeyState(state, company.key);
    const controls = element("div", "ctl");
    controls.append(state, button(t("تغییر"), "btn", "change-key"), button(t("برداشتن"), "btn danger", "remove-company"));
    const row = element("div", "row");
    row.append(label, controls);
    rows.append(row);
    for (const model of company.models) rows.append(modelRow(model));
    const more = button("", "nb-link more-models", "more");
    more.append(...withName("+ مدل دیگری از {name}", company.name));
    rows.append(more);
    return rows;
  }

  function modelRow(/** @type {AddedModel} */ model) {
    const row = element("div", "model-row");
    row.dataset.model = model.choice;
    const name = element("span", "model-name");
    name.append(element("bdi", "", model.name), " ", element("span", "hint", priceText(model.price)));
    const remove = button("✕", "", "remove-model");
    remove.title = t("برداشتن");
    remove.setAttribute("aria-label", t("برداشتن: {name}", { name: model.name }));
    row.append(name, remove);
    return row;
  }

  function priceText(/** @type {Price} */ price) {
    const text = t("هر میلیون توکن: ورودی {input} دلار، خروجی {output} دلار", { input: rounded(price.input), output: rounded(price.output) });
    return price.from === "reader" ? text + t(" (قیمتی که خودتان نوشتید)") : text;
  }

  /** A price as the windows write it: no more decimals than it needs. */
  const rounded = (/** @type {number} */ usd) => Number(usd.toFixed(4));

  function button(/** @type {string} */ text, /** @type {string} */ className, /** @type {string} */ act) {
    const made = /** @type {HTMLButtonElement} */ (element("button", className, text));
    made.type = "button";
    made.dataset.modelsAct = act;
    return made;
  }

  /** @returns {Company | undefined} */
  const companyOf = (/** @type {string} */ id) => shown?.companies.find(company => company.id === id);

  /** A kind of company by its name in the app, as "Add a model" shows it. */
  function kindName(/** @type {string} */ kind) {
    return kind === OTHER ? t("شرکت دیگر") : shown?.companyKinds.find(each => each.id === kind)?.name ?? kind;
  }

  // "Add a model", one step at a time

  function open(/** @type {typeof adding} */ step) {
    adding = step;
    box.hidden = !adding;
    addButton.hidden = !!adding;
    if (!adding) return box.replaceChildren();
    box.replaceChildren(...drawStep());
    // The step's first box or button that can be used: the price boxes may be hidden, a model already added can't be picked.
    const first = /** @type {(HTMLInputElement | HTMLButtonElement)[]} */ ([...box.querySelectorAll("input, button")])
      .find(each => !each.disabled && each.getClientRects().length > 0);
    (first ?? box).focus();
  }

  function close() {
    const wasOpen = !!adding;
    open(null);
    if (wasOpen) addButton.focus();
  }

  /** @returns {HTMLElement[]} */
  function drawStep() {
    switch (adding?.step) {
      case "company": return companyStep();
      case "key": return keyStep(adding);
      case "model": return modelStep(adding);
      case "trial": return trialStep(adding);
      default: return [];
    }
  }

  function heading(/** @type {(Node | string)[]} */ ...text) {
    const made = element("h3");
    made.append(...text);
    return made;
  }

  /** @returns {HTMLElement} */
  function buttonRow(/** @type {HTMLElement[]} */ ...buttons) {
    const row = element("div", "buttons");
    row.append(...buttons);
    return row;
  }

  const cancelButton = (text = t("انصراف")) => button(text, "btn", "cancel");

  function companyStep() {
    const kinds = element("div", "kinds");
    for (const kind of shown?.companyKinds ?? []) {
      const choice = button(kindName(kind.id), "btn", "kind");
      choice.dataset.kind = kind.id;
      if (kind.id !== OTHER) choice.lang = "en";
      kinds.append(choice);
    }
    return [
      heading(t("افزودن مدل")),
      element("p", "", t("مدل از کدام شرکت؟")),
      kinds,
      element("p", "hint", t("«شرکت دیگر» یعنی هر شرکتی که رابط برنامه‌نویسی‌اش به سبک OpenAI است. نام و نشانی‌اش را خودتان می‌نویسید.")),
      buttonRow(cancelButton()),
    ];
  }

  /** A company chosen in the first step: its list of models if its key works, otherwise its key. */
  function kindChosen(/** @type {string} */ kind) {
    const connected = kind === OTHER ? undefined : companyOf(kind);
    if (connected?.key.entered && !connected.key.rejected) return listModels(connected.id);
    open({ step: "key", kind, companyId: connected?.id ?? null, changing: false });
  }

  function keyStep(/** @type {{ kind: string, companyId: string | null, changing: boolean }} */ step) {
    const company = step.companyId ? companyOf(step.companyId) : undefined;
    const name = company?.name ?? kindName(step.kind);
    const form = /** @type {HTMLFormElement} */ (element("form", "keyform"));
    form.id = "add-key-form";
    const title = step.changing ? heading(...withName("کلید تازه برای {name}", name))
      : step.kind === OTHER && !company ? heading(t("وصل کردن شرکت دیگر"))
      : heading(...withName("وصل کردن {name}", name));
    if (step.kind === OTHER && !company) {
      form.append(
        field("add-name", t("نام شرکت"), "text"),
        field("add-address", t("نشانی رابط شرکت"), "text", "https://api.example.com/v1"),
        element("p", "hint", t("نشانی را از راهنمای همان شرکت بردارید: نشانی‌ای که برای ابزارهای سازگار با OpenAI می‌دهد.")));
    }
    form.append(
      field("add-key", t("کلید حساب {name}", { name }), "password", t("کلید را اینجا بچسبانید")),
      element("p", "hint", t("کلید رمزشده و فقط روی همین کامپیوتر نگه داشته می‌شود. بعد از ذخیره، فقط چهار حرف آخرش نشان داده می‌شود.")),
      errorLine(),
      buttonRow(submit(step.changing ? t("ذخیره‌ی کلید") : t("وصل شدن")), cancelButton()));
    form.addEventListener("submit", event => {
      event.preventDefault();
      connect(step, form);
    });
    return [title, form];
  }

  /** A text box with its label above it; an address or a key reads left to right. */
  function field(/** @type {string} */ id, /** @type {string} */ label, /** @type {string} */ type, placeholder = "") {
    const made = element("label", "field");
    const input = /** @type {HTMLInputElement} */ (element("input"));
    input.id = id;
    input.type = type;
    input.autocomplete = "off";
    input.spellcheck = false;
    if (placeholder) input.placeholder = placeholder;
    if (id !== "add-name") input.dir = "ltr";
    made.append(element("span", "", label), input);
    return made;
  }

  function submit(/** @type {string} */ text) {
    const made = /** @type {HTMLButtonElement} */ (element("button", "primary small", text));
    made.type = "submit";
    return made;
  }

  function errorLine() {
    const line = element("p", "said error");
    line.hidden = true;
    line.setAttribute("aria-live", "polite");
    return line;
  }

  /** Says what went wrong under the step's boxes; or, not as a problem, what the app is doing. */
  function say(/** @type {string} */ text, problem = true) {
    const line = /** @type {HTMLElement | null} */ (box.querySelector(".said"));
    if (!line) return;
    line.className = `said ${problem ? "error" : "hint"}`;
    line.textContent = text;
    line.hidden = false;
  }

  const typed = (/** @type {string} */ id) => /** @type {HTMLInputElement} */ (byId(id)).value.trim();

  /** While the app works on a step, its buttons wait. */
  function waiting(/** @type {boolean} */ on) {
    for (const each of /** @type {NodeListOf<HTMLButtonElement>} */ (box.querySelectorAll("button"))) each.disabled = on;
  }

  async function connect(
    /** @type {{ kind: string, companyId: string | null, changing: boolean }} */ step, /** @type {HTMLFormElement} */ form) {
    const key = typed("add-key");
    let request;
    if (step.companyId) request = { companyId: step.companyId, key };
    else if (step.kind === OTHER) {
      const name = typed("add-name");
      const address = typed("add-address");
      if (!name || !address) return say(t("نام و نشانی شرکت را بنویسید."));
      request = { kind: OTHER, name, address, key };
    } else request = { kind: step.kind, key };
    if (!key) return say(t("کلید خالی است. آن را اینجا بچسبانید."));

    waiting(true);
    say(t("در حال وصل شدن…"), false);
    try {
      const reply = await ask("api/models/connect", request);
      if (adding?.step !== "key" || !form.isConnected) return;
      if (reply.problem) return say(problemText(reply.problem));
      showSettings(reply.settings);
      if (step.changing) {
        close();
        flash(t("کلید ذخیره شد."));
        return;
      }
      open({ step: "model", companyId: reply.companyId, models: reply.models, problem: null });
    } catch (failure) {
      // The app says 400 when the address typed is not a web address it can call.
      say(String(/** @type {Error} */ (failure).message) === "400" && step.kind === OTHER && !step.companyId
        ? t("این نشانی درست نیست. نشانی کامل را بنویسید، مثلاً https://api.example.com/v1")
        : NOT_DONE);
    } finally {
      waiting(false);
    }
  }

  /** "Another model from …": the company's list, read again with its key. */
  async function listModels(/** @type {string} */ companyId) {
    open({ step: "model", companyId, models: null, problem: null });
    let reply;
    try {
      reply = await ask(`api/models/list?company=${encodeURIComponent(companyId)}`);
    } catch {
      reply = { problem: "failed" };
    }
    if (adding?.step !== "model" || adding.companyId !== companyId) return;
    open({ step: "model", companyId, models: reply.models ?? [], problem: reply.problem ?? null });
  }

  function modelStep(/** @type {{ companyId: string, models: OfferedModel[] | null, problem: string | null }} */ step) {
    const company = companyOf(step.companyId);
    const title = heading(...withName("یک مدل از {name}", company?.name ?? ""));
    if (step.problem) {
      const fix = step.problem === "key-rejected" || step.problem === "key-missing";
      return [title, element("p", "error", problemText(step.problem)),
        buttonRow(...(fix ? [button(t("وارد کردن کلید"), "btn", "change-key")] : []), cancelButton(t("بستن")))];
    }
    if (!step.models) return [title, element("p", "hint", t("در حال گرفتن فهرست مدل‌ها…")), buttonRow(cancelButton())];
    if (step.models.length === 0)
      return [title, element("p", "hint", t("این شرکت هیچ مدلی برای نوشتن جواب نداد.")), buttonRow(cancelButton(t("بستن")))];

    const added = new Set(company?.models.map(model => model.id));
    const list = element("div", "nb-choices model-choices");
    list.setAttribute("role", "radiogroup");
    list.setAttribute("aria-label", t("مدل"));
    for (const model of step.models) {
      const choice = element("label", "nb-choice");
      const pick = /** @type {HTMLInputElement} */ (element("input"));
      pick.type = "radio";
      pick.name = "add-pick";
      pick.value = model.id;
      pick.disabled = added.has(model.id);
      const name = element("span", "nb-choice-name");
      name.append(element("bdi", "", model.name),
        element("span", "hint", added.has(model.id) ? t("اضافه شده") : model.price ? priceText(model.price) : t("قیمتش را برنامه نمی‌داند")));
      choice.dataset.find = `${model.name} ${model.id}`.toLowerCase();
      choice.append(pick, name);
      list.append(choice);
    }
    const prices = element("div", "prices");
    prices.hidden = true;
    const both = element("div", "price-fields");
    both.append(field("add-input", t("ورودی"), "text", "0.5"), field("add-output", t("خروجی"), "text", "2"));
    for (const input of both.querySelectorAll("input")) input.inputMode = "decimal";
    prices.append(element("p", "", t("قیمت این مدل را برنامه نمی‌داند، و بی‌قیمت نمی‌شود هزینه را نگه داشت. قیمت‌ها را از صفحه‌ی قیمت‌های همان شرکت بنویسید، به دلار برای هر میلیون توکن:")), both);
    list.addEventListener("change", () => {
      prices.hidden = !!chosenModel(step.models)?.price;
    });

    const parts = [title];
    if (step.models.length > SEARCHED_FROM) {
      const search = /** @type {HTMLInputElement} */ (element("input", "model-search"));
      search.type = "search";
      search.placeholder = t("جست‌وجو در مدل‌ها…");
      search.setAttribute("aria-label", t("جست‌وجو در مدل‌ها"));
      search.autocomplete = "off";
      search.spellcheck = false;
      search.dir = "ltr";
      search.addEventListener("input", () => {
        const words = search.value.trim().toLowerCase();
        for (const choice of /** @type {NodeListOf<HTMLElement>} */ (list.querySelectorAll(".nb-choice")))
          choice.hidden = !!words && !(choice.dataset.find ?? "").includes(words);
      });
      parts.push(search);
    }
    parts.push(list, prices,
      element("p", "hint", t("امتحان، توضیح یک کلمه در یک جمله است. هزینه‌اش، معمولاً کمتر از یک سنت، در حساب هزینه‌ها می‌آید.")),
      errorLine(),
      buttonRow(button(t("امتحان و افزودن"), "primary small", "try"), cancelButton()));
    return parts;
  }

  /** @returns {OfferedModel | undefined} */
  function chosenModel(/** @type {OfferedModel[]} */ models) {
    const picked = /** @type {HTMLInputElement | null} */ (box.querySelector("input[name=add-pick]:checked"));
    return picked ? models.find(model => model.id === picked.value) : undefined;
  }

  /** A price as typed: Persian digits and decimal point too; NaN when it isn't a number. */
  function priceTyped(/** @type {string} */ id) {
    const text = typed(id).replace(/[۰-۹]/g, digit => String(digit.charCodeAt(0) - PERSIAN_ZERO)).replace(/[٫,]/g, ".");
    return /^\d*\.?\d+$/.test(text) ? Number(text) : NaN;
  }

  async function tryModel() {
    if (adding?.step !== "model" || !adding.models) return;
    const { companyId, models } = adding;
    const model = chosenModel(models);
    if (!model) return say(t("یک مدل انتخاب کنید."));
    /** @type {{ inputPrice?: number, outputPrice?: number }} */
    let prices = {};
    if (!model.price) {
      const [inputPrice, outputPrice] = [priceTyped("add-input"), priceTyped("add-output")];
      if (![inputPrice, outputPrice].every(price => price > 0 && price <= MOST_PRICE))
        return say(t("هر دو قیمت را به دلار بنویسید، مثلاً ۰٫۵."));
      prices = { inputPrice, outputPrice };
    }

    /** @type {TrialStep} */
    const trying = { step: "trial", companyId, model, back: models, result: null };
    open(trying);
    /** @type {Trial} */
    let result;
    try {
      const reply = await ask("api/models/try", { companyId, modelId: model.id, name: model.name, ...prices });
      showSettings(reply.settings);
      result = reply;
    } catch {
      result = { added: false, choice: null, problem: "failed", sentence: "", lines: [], kind: null, totalMs: null, costNanoUsd: null };
    }
    // The reader closed "Add a model" while the trial ran.
    if (!isOpenOn(trying)) {
      if (result.added) flash(t("{name} اضافه شد.", { name: model.name }));
      return;
    }
    open({ ...trying, result });
  }

  const isOpenOn = (/** @type {object} */ step) => adding === step;

  function trialStep(/** @type {{ model: OfferedModel, result: Trial | null }} */ step) {
    const title = heading(...withName("امتحان {name}", step.model.name));
    const { result } = step;
    if (!result) {
      const working = element("p", "hint", t("در حال توضیح یک کلمه…"));
      working.setAttribute("role", "status");
      // Leaving doesn't stop the trial: the model is added when it passes.
      return [title, working, buttonRow(cancelButton())];
    }
    const parts = [title];
    if (result.added) parts.push(element("p", "ok", t("✓ اضافه شد. حالا در بخش «جست‌وجو» می‌شود انتخابش کرد.")));
    else {
      const why = element("p", "error", [t("اضافه نشد."), problemText(result.problem ?? "failed")].join(" "));
      why.setAttribute("role", "alert");
      parts.push(why);
    }
    if (result.lines.length > 0) {
      const sentence = element("p", "hint");
      const tried = element("bdi", "", result.sentence);
      tried.lang = "en";
      sentence.append(t("جمله‌ی امتحان:"), " ", tried);
      parts.push(sentence, answerCard(result));
    }
    if (result.totalMs !== null && result.costNanoUsd !== null) {
      parts.push(element("p", "hint", t("{seconds} ثانیه، {cost} دلار", {
        seconds: figure((result.totalMs / 1000).toFixed(1)),
        cost: figure((result.costNanoUsd / 1e9).toFixed(4)),
      })));
    }
    parts.push(result.added
      ? buttonRow(button(t("همین مدل جواب بدهد"), "primary small", "use"), cancelButton(t("تمام")))
      : buttonRow(button(t("امتحان مدل دیگر"), "btn", "back"), cancelButton(t("بستن"))));
    return parts;
  }

  /** The trial's answer as the panel would show its first lines: the Expression, its kind, the meaning, the equivalents. */
  function answerCard(/** @type {Trial} */ result) {
    const line = (/** @type {string} */ label) => result.lines.find(each => each.label === label)?.text ?? "";
    const card = element("div", "nb-full trial");
    const head = element("div", "head");
    head.dir = "ltr";
    const expression = element("span", "expression", line("EXPRESSION"));
    expression.lang = "en";
    head.append(expression);
    if (result.kind) head.append(element("span", "kind", result.kind));
    const meaning = element("div", "meaning");
    const equivalents = element("div", "equivalents");
    notebookSection.showLine(meaning, line("MEANING"));
    notebookSection.showLine(equivalents, line("EQUIVALENTS"));
    card.append(head, meaning, equivalents);
    return card;
  }

  // What the section's buttons do

  async function act(/** @type {HTMLElement} */ target) {
    const what = target.dataset.modelsAct;
    // A company's row names its company; "Add a model" is on one.
    const companyId = /** @type {HTMLElement | null} */ (target.closest("[data-company]"))?.dataset.company
      ?? (adding && "companyId" in adding ? adding.companyId : null);
    const company = companyId ? companyOf(companyId) : undefined;
    switch (what) {
      case "kind": return kindChosen(target.dataset.kind ?? "");
      case "cancel": return close();
      case "change-key":
        // From a company's row the key is all that changes; inside "Add a model", its list comes next.
        if (company) open({ step: "key", kind: company.kind, companyId: company.id, changing: !box.contains(target) });
        return;
      case "more": return company && listModels(company.id);
      case "try": return tryModel();
      case "back":
        if (adding?.step === "trial") open({ step: "model", companyId: adding.companyId, models: adding.back, problem: null });
        return;
      case "use":
        if (adding?.step === "trial" && adding.result?.choice) await use(adding.result.choice, adding.model.name);
        return;
      case "remove-model": return removeModel(/** @type {HTMLElement} */ (target.closest("[data-model]")).dataset.model ?? "");
      case "remove-company": return company && removeCompany(company);
    }
  }

  /** The model just added answers from now on. */
  async function use(/** @type {string} */ choice, /** @type {string} */ name) {
    try {
      showSettings(await ask("api/settings", { model: choice }));
      close();
      flash(t("حالا {name} جواب می‌دهد.", { name }));
    } catch {
      flash(t("تنظیم ذخیره نشد. دوباره امتحان کنید."));
    }
  }

  function removeModel(/** @type {string} */ choice) {
    const model = shown?.companies.flatMap(company => company.models).find(each => each.choice === choice);
    if (!model) return;
    const content = shown?.model === choice ? [element("p", "", t("این مدل الان جواب می‌دهد. بعد از برداشتن، Sonnet جواب می‌دهد."))] : [];
    openDialog(t("{name} از فهرست مدل‌ها برداشته شود؟", { name: model.name }), content, [{
      text: t("برداشتن مدل"),
      kind: "primary small danger",
      work: () => removed({ model: choice }),
    }], "cancel", focusBackFrom(document.activeElement));
  }

  function removeCompany(/** @type {Company} */ company) {
    openDialog(t("کلید {name} و مدل‌هایش برداشته شود؟", { name: company.name }),
      [element("p", "", t("کلید از این کامپیوتر پاک می‌شود. هزینه‌ی جست‌وجوهای قبلی در حساب هزینه‌ها می‌ماند."))], [{
        text: t("برداشتن شرکت"),
        kind: "primary small danger",
        work: () => removed({ companyId: company.id }),
      }], "cancel", focusBackFrom(document.activeElement));
  }

  async function removed(/** @type {{ model?: string, companyId?: string }} */ request) {
    try {
      showSettings(await ask("api/models/remove", request));
      flash(t("برداشته شد."));
      return true;
    } catch {
      flash(NOT_DONE);
      return false;
    }
  }

  /**
   * Where the focus goes when a window over the section closes: back on the button it was
   * opened from; when that is gone with what it removed, on the section's first button now.
   */
  function focusBackFrom(/** @type {Element | null} */ before) {
    return () => {
      if (before instanceof HTMLElement && before.isConnected) return before.focus();
      /** @type {HTMLElement} */ (document.querySelector("#companies button") ?? addButton).focus();
    };
  }

  addButton.addEventListener("click", () => open({ step: "company" }));
  byId("models").addEventListener("click", event => {
    const target = /** @type {HTMLElement | null} */ (/** @type {HTMLElement} */ (event.target).closest("[data-models-act]"));
    if (target && !(/** @type {HTMLButtonElement} */ (target).disabled)) act(target);
  });
  // Esc leaves "Add a model", as «انصراف» does.
  box.addEventListener("keydown", event => {
    if (event.key === "Escape" && !document.querySelector(".nb-shade")) close();
  });

  return { render };
})();
