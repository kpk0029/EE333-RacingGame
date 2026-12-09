using System.Globalization;
using System.Text.Json;

namespace RacingGame.Controller.Persistence;

// JSON error wording shared by the track loader and progress reader.
internal static class JsonText
{
    public const string JsonField = "json";

    public const int LongestTextShown = 32;

    public static string UnreadableText(InvalidOperationException ex)
    {
        return "The text in the file could not be read. " + ex.Message;
    }

    public static string Describe(JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                return "an object";
            case JsonValueKind.Array:
                return "a list";
            case JsonValueKind.String:
                return "text";
            case JsonValueKind.Number:
                return "a number";
            case JsonValueKind.True:
            case JsonValueKind.False:
                return "true/false";
            case JsonValueKind.Null:
                return "null";
            default:
                return "not a value";
        }
    }

    public static string Raw(JsonElement value)
    {
        return Shorten(value.GetRawText());
    }

    public static string Shorten(string text)
    {
        if (text.Length <= LongestTextShown)
        {
            return text;
        }
        else
        {
            return text.Substring(0, LongestTextShown) + "...";
        }
    }

    public static string Format(double number)
    {
        string format;
        if (Math.Abs(number) < 1e15)
        {
            format = "0.###";
        }
        else
        {
            format = "G6";
        }

        return number.ToString(format, CultureInfo.InvariantCulture);
    }
}
