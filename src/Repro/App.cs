using Foundation;
using UIKit;

namespace Repro;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp() => MauiApp.CreateBuilder().UseMauiApp<App>().Build();
}

public class App : Application
{
	public App() => UserAppTheme = AppTheme.Light;

	protected override Window CreateWindow(IActivationState? activationState) => new(CreatePage());

	static ContentPage CreatePage()
	{
		(string Id, TextDecorations Decoration, Label Label)[] cases =
		[
			// Bug: set on the Label, text in Spans
			("bug-underline", TextDecorations.Underline, new Label { TextDecorations = TextDecorations.Underline, FormattedText = Spans(TextDecorations.None) }),
			("bug-strikethrough", TextDecorations.Strikethrough, new Label { TextDecorations = TextDecorations.Strikethrough, FormattedText = Spans(TextDecorations.None) }),

			// Control: set on the Label, using Text
			("control-underline", TextDecorations.Underline, new Label { TextDecorations = TextDecorations.Underline, Text = "First span, second span" }),
			("control-strikethrough", TextDecorations.Strikethrough, new Label { TextDecorations = TextDecorations.Strikethrough, Text = "First span, second span" }),

			// Workaround: set on every Span
			("workaround-underline", TextDecorations.Underline, new Label { FormattedText = Spans(TextDecorations.Underline) }),
			("workaround-strikethrough", TextDecorations.Strikethrough, new Label { FormattedText = Spans(TextDecorations.Strikethrough) }),
		];

		var stack = new VerticalStackLayout { Padding = new Thickness(20, 70, 20, 0), Spacing = 8 };

		foreach (var (id, _, label) in cases)
		{
			stack.Add(new Label { Text = id, FontSize = 12, Margin = new Thickness(0, 12, 0, 0) });
			stack.Add(label);
		}

		var page = new ContentPage { Content = stack };
		page.Loaded += async (_, _) =>
		{
			await Task.Delay(TimeSpan.FromSeconds(2));

			var lines = cases.Select(item => Describe(item.Id, item.Decoration, item.Label));
			var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "results.txt");
			File.WriteAllLines(path + ".partial", lines);
			File.Move(path + ".partial", path, true);
		};

		return page;
	}

	// TextDecorations.None leaves the property unset on the Spans
	static FormattedString Spans(TextDecorations decorations)
	{
		var text = new FormattedString { Spans = { new Span { Text = "First span, " }, new Span { Text = "second span" } } };

		if (decorations is not TextDecorations.None)
		{
			foreach (var span in text.Spans)
			{
				span.TextDecorations = decorations;
			}
		}

		return text;
	}

	// Counts the characters that carry the decoration in the text UIKit draws
	static string Describe(string id, TextDecorations decoration, Label label)
	{
		var attributedText = ((UILabel)label.Handler!.PlatformView!).AttributedText!;
		var key = decoration is TextDecorations.Underline ? UIStringAttributeKey.UnderlineStyle : UIStringAttributeKey.StrikethroughStyle;
		var decorated = 0;

		for (nint index = 0; index < attributedText.Length; index++)
		{
			if (attributedText.GetAttribute(key, index, out _) is NSNumber style && style.Int32Value != 0)
			{
				decorated++;
			}
		}

		return $"RESULT case={id} decoratedCharacters={decorated}/{attributedText.Length}";
	}
}
