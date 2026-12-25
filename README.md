# .NET MAUI iOS: Label.TextDecorations is ignored with FormattedText

Reported as [dotnet/maui#42423](https://github.com/dotnet/maui/issues/42423).

On iOS, `TextDecorations` set on a `Label` does not reach the `Span`s of its `FormattedText`, so no underline or strikethrough shows.

```sh
./run.sh
```

It builds the app, creates an iOS 27.2 simulator, reads the `AttributedText` of each native `UILabel`, checks the results and deletes the simulator.

| Leg | TextDecorations set on | Text | Expected | Observed |
| --- | --- | --- | --- | --- |
| Bug | `Label` | `FormattedText` | Decorated | Not decorated |
| Control | `Label` | `Text` | Decorated | Same |
| Workaround | Each `Span` | `FormattedText` | Decorated | Same |

The workflow is green only when the bug reproduces and the other two legs behave.

Versions: .NET SDK 11.0.100, workload set 11.0.100.1, Microsoft.Maui.Controls 11.0.20, Xcode 27.2, iOS 27.2 simulator (iPhone 17 Pro). Needs an Apple silicon Mac.

<img src="docs/screen.png" width="300" alt="The bug labels have no underline or strikethrough; the control and workaround labels do">

CI run: https://github.com/TheCodeTraveler/maui-ios-formattedtext-textdecorations-repro/actions/runs/51729157309
