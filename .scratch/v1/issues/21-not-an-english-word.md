# Lookups on text that isn't an English word

Type: grilling
Status: open
Map: [Realtime Dictionary v1](../map.md)

## Question

A Lookup normally starts on an English word inside an English sentence (Ctrl+click, or the opt-in double-click or Dictionary Mode; [How a lookup starts on the PC](15-how-a-lookup-starts.md)). What should the panel do when it doesn't?

- **Not English:** a French or Persian word inside English text, or a whole page in another language. Other languages are out of scope (map), so this is only about what the reader sees.
- **Not a word to explain:** a number, a date, a web or email address, a piece of code, a symbol, or empty space between words or lines.
- **A name:** a person, a place, a brand. Explain it, say it is a name, or skip it?
- **Text already selected:** the reader has selected a few words or a whole sentence and Ctrl+clicks inside it. Is the selection a hint for the Expression, or ignored?
- **No ordinary sentence:** a very long sentence (a 200-word legal sentence), or no sentence at all (a heading, a menu item, a button, a caption).

For each case: is a Lookup made at all, is it saved to the Notebook, and does it cost a model call? Where the model is the one that notices (for example a name), the answer may need one more labelled line in the [Explanation contract](11-explanation-contract.md).
