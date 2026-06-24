using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace EchoCL.UI.Helpers;

public static class MotdHelper
{
    private static readonly Dictionary<string, Color> _darkColorMap = new()
    {
        { "0", Color.FromRgb(0, 0, 0) },
        { "1", Color.FromRgb(0, 0, 170) },
        { "2", Color.FromRgb(0, 170, 0) },
        { "3", Color.FromRgb(0, 170, 170) },
        { "4", Color.FromRgb(170, 0, 0) },
        { "5", Color.FromRgb(170, 0, 170) },
        { "6", Color.FromRgb(255, 170, 0) },
        { "7", Color.FromRgb(170, 170, 170) },
        { "8", Color.FromRgb(85, 85, 85) },
        { "9", Color.FromRgb(85, 85, 255) },
        { "a", Color.FromRgb(85, 255, 85) },
        { "b", Color.FromRgb(85, 255, 255) },
        { "c", Color.FromRgb(255, 85, 85) },
        { "d", Color.FromRgb(255, 85, 255) },
        { "e", Color.FromRgb(255, 255, 85) },
        { "f", Color.FromRgb(255, 255, 255) }
    };

    private static readonly Dictionary<string, Color> _lightColorMap = new()
    {
        { "0", Color.FromRgb(51, 51, 51) },
        { "1", Color.FromRgb(0, 48, 135) },
        { "2", Color.FromRgb(0, 128, 0) },
        { "3", Color.FromRgb(0, 122, 122) },
        { "4", Color.FromRgb(161, 0, 0) },
        { "5", Color.FromRgb(128, 0, 128) },
        { "6", Color.FromRgb(204, 112, 0) },
        { "7", Color.FromRgb(102, 102, 102) },
        { "8", Color.FromRgb(68, 68, 68) },
        { "9", Color.FromRgb(0, 68, 204) },
        { "a", Color.FromRgb(0, 153, 0) },
        { "b", Color.FromRgb(0, 161, 161) },
        { "c", Color.FromRgb(204, 0, 0) },
        { "d", Color.FromRgb(194, 0, 194) },
        { "e", Color.FromRgb(179, 160, 0) },
        { "f", Color.FromRgb(136, 136, 136) }
    };

    private static readonly Regex _motdCodeRegex = new(@"§[0-9a-fklmnor]", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static void RenderMotd(TextBlock textBlock, string motd, bool isDarkMode)
    {
        textBlock.Inlines.Clear();

        if (string.IsNullOrEmpty(motd))
            return;

        var colorMap = isDarkMode ? _darkColorMap : _lightColorMap;
        var currentColor = colorMap["f"];
        var isBold = false;
        var isItalic = false;
        var isUnderline = false;
        var isStrikethrough = false;

        motd = motd.Replace("\r\n", "\n").Replace("\r", "\n");
        var lines = motd.Split('\n');

        for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
        {
            var line = lines[lineIndex];
            var parts = _motdCodeRegex.Split(line);
            var matches = _motdCodeRegex.Matches(line);

            int matchIndex = 0;
            foreach (var part in parts)
            {
                if (!string.IsNullOrEmpty(part))
                {
                    var run = new Run(part)
                    {
                        Foreground = new SolidColorBrush(currentColor),
                        FontWeight = isBold ? FontWeights.Bold : FontWeights.Normal,
                        FontStyle = isItalic ? FontStyles.Italic : FontStyles.Normal
                    };

                    if (isUnderline || isStrikethrough)
                    {
                        run.TextDecorations = new TextDecorationCollection();
                        if (isUnderline)
                            run.TextDecorations.Add(TextDecorations.Underline);
                        if (isStrikethrough)
                            run.TextDecorations.Add(TextDecorations.Strikethrough);
                    }

                    textBlock.Inlines.Add(run);
                }

                if (matchIndex < matches.Count)
                {
                    var code = matches[matchIndex].Value[1].ToString().ToLower();

                    if (colorMap.ContainsKey(code))
                    {
                        currentColor = colorMap[code];
                        isBold = false;
                        isItalic = false;
                        isUnderline = false;
                        isStrikethrough = false;
                    }
                    else
                    {
                        switch (code)
                        {
                            case "l":
                                isBold = true;
                                break;
                            case "o":
                                isItalic = true;
                                break;
                            case "n":
                                isUnderline = true;
                                break;
                            case "m":
                                isStrikethrough = true;
                                break;
                            case "r":
                                currentColor = colorMap["f"];
                                isBold = false;
                                isItalic = false;
                                isUnderline = false;
                                isStrikethrough = false;
                                break;
                        }
                    }

                    matchIndex++;
                }
            }

            if (lineIndex < lines.Length - 1)
            {
                textBlock.Inlines.Add(new LineBreak());
            }
        }
    }
}
