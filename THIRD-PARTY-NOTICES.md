# Third-party notices

Realtime Dictionary is made of its own code and of the parts below. Each part's licence allows it to be used in an app that is sold; what they ask is that their licence and copyright notice go with the app. The install step puts this file beside the program, and the licence texts in the `licenses` folder next to it.

## In the tray app

The program carries its own .NET, so the .NET parts are inside it too.

| Part | Version | What it does here | Licence | Copyright |
|---|---|---|---|---|
| .NET runtime, ASP.NET Core runtime, Windows Desktop runtime | 10.0, the one the .NET 10 SDK that builds the app comes with (10.0.15 when this list was written) | Run the program, its local server and its windows | MIT, for every 10.0 release | .NET Foundation and Contributors |
| Anthropic C# SDK (`Anthropic`) | 13.17.0 | Calls Claude | Apache License 2.0; MIT for the parts written before version 13 | Anthropic, PBC |
| `Microsoft.Extensions.AI.Abstractions` | 10.5.1 | Used by the Anthropic C# SDK | MIT | Microsoft Corporation |
| Open XML SDK (`DocumentFormat.OpenXml`, `DocumentFormat.OpenXml.Framework`) | 3.5.1 | Writes the Notebook's backup workbook | MIT | Microsoft Corporation |
| `Microsoft.Data.Sqlite`, `Microsoft.Data.Sqlite.Core` | 11.0.0 | Read and write the Notebook | MIT | Microsoft Corporation |
| SQLitePCLRaw (`SQLitePCLRaw.bundle_e_sqlite3`, `SQLitePCLRaw.config.e_sqlite3`, `SQLitePCLRaw.core`, `SQLitePCLRaw.provider.e_sqlite3`) | 3.0.5 | Connect .NET to SQLite | Apache License 2.0 | SourceGear, LLC |
| SQLite (the `SQLite` package, SourceGear's build) | 3.53.4 | The Notebook's database engine | Public domain | None claimed |
| WebView2 SDK (`Microsoft.Web.WebView2`) | 1.0.4370.26 | Shows the windows' pages in Windows' own web view | BSD-style licence from Microsoft; its notice lists the parts it includes | Microsoft Corporation |
| Windows SDK for .NET (`Microsoft.Windows.SDK.NET.dll` and `WinRT.Runtime.dll`, from `Microsoft.Windows.SDK.NET.Ref`) | 10.0.19041.57 | Reads the text of the reading apps' windows with Windows' own text recognition | Microsoft's licence terms for the Windows SDK (https://aka.ms/WinSDKLicenseURL); the .NET tools add these two files to every app that uses Windows' own features | Microsoft Corporation |
| Vazirmatn font | 33.0.3 | The Persian font of the windows | SIL Open Font License 1.1 | The Vazirmatn Project Authors |

The windows' pages are shown by the Microsoft Edge WebView2 Runtime, which is not shipped with the app: it comes with Windows 11, and on Windows 10 with Microsoft Edge's updates (where it is missing, Microsoft gives it free).

## In the browser extension

| Part | Version | What it does here | Licence | Copyright |
|---|---|---|---|---|
| Vazirmatn font | 33.0.3 | The panel's Persian font | SIL Open Font License 1.1 | The Vazirmatn Project Authors |

The extension has no other library: it is plain JavaScript. Its licence text is beside the font, in `extension/src/fonts/Vazirmatn-OFL.txt`.

## Not shipped

The tools that build and test the app are not part of what is installed: the .NET SDK, Playwright, TypeScript and the `@types` packages (MIT and Apache License 2.0). The app's icon was drawn for this project.

## Selling the app

This is about the licences of these parts only. What else has to change before the app is sold (the API key moves to a hosted service) is in [ADR 0003](docs/adr/0003-tray-app-is-the-part-1-backend.md).

- **MIT, Apache License 2.0, the WebView2 SDK's BSD-style licence, and public domain:** use in a paid app is allowed. The licence and the copyright notice must go with the app; Apache 2.0 also asks that changes made to its files be marked, and none were made.
- **SIL Open Font License 1.1:** the font may be bundled with an app that is sold. The font itself may not be sold on its own, and a changed copy may not be called Vazirmatn.

## Licence texts

In the `licenses` folder (in the project: `tray/licenses/`):

- `dotnet-LICENSE.txt`: the MIT licence of .NET; `dotnet-runtime-THIRD-PARTY-NOTICES.txt` and `aspnetcore-THIRD-PARTY-NOTICES.txt`: the parts .NET itself includes.
- `Anthropic-LICENSE.txt` and `Anthropic-LICENSE-MIT.txt`: the Anthropic C# SDK's licence (Apache License 2.0), and the MIT licence that still covers what was written before version 13.
- `Apache-2.0.txt`: the Apache License 2.0, for SQLitePCLRaw.
- `Microsoft.Web.WebView2-LICENSE.txt` and `Microsoft.Web.WebView2-NOTICE.txt`: the WebView2 SDK's licence and the notices of what it includes.
- `Vazirmatn-OFL.txt`: the font's licence.

The MIT licence, for `Microsoft.Extensions.AI.Abstractions`, the Open XML SDK and `Microsoft.Data.Sqlite` (each © Microsoft Corporation):

```
The MIT License (MIT)

Copyright (c) Microsoft Corporation

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

SQLitePCLRaw, © SourceGear, LLC, is licensed under the Apache License, Version 2.0 (`Apache-2.0.txt`). SQLite is in the public domain: https://sqlite.org/copyright.html.
