# Part 1 setup: the tray app as the backend

Type: grilling
Status: open
Blocked by: 18
Map: [Realtime Dictionary v1](../map.md)

## Question

"Part 1 architecture" ([18](18-part-1-architecture.md), [research](../research/part-1-architecture.md)) recommends that the Windows tray app be the backend in part 1: it holds the Meaning Engine, the API key, the Notebook and the cost counter, and the Chrome and Edge extension talks to it through a local address. Three things need the user's decision:

1. **The key on the PC.** Accept the tray app as the part 1 backend, with the API key stored encrypted on the PC? This only works for personal use (flagged); before selling, the engine moves to a hosted backend and the extension doesn't change. The other choice is a hosted backend from day one: more to set up and keep running now, but it follows the map's key rule to the letter.
2. **A spending safety net.** Set up a separate Anthropic workspace for the app, with a $20 monthly limit and an email at $10, on top of the app's own $10 notice and $20 stop?
3. **When the tray app isn't running** (or hasn't started yet after sign-in): is a one-line message in the panel enough, or should the extension be able to start it (this needs native messaging's registry entries)?

The answers decide whether `STEP-BY-STEP.md` moves the .NET install (E1) before the first backend step (D3).
