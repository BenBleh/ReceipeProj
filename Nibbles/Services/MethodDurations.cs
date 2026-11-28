using System.Globalization;
using System.Text.RegularExpressions;

namespace Nibbles.Services;

public sealed record MethodDuration(int Start, int Length, string Text, double MinimumSeconds, double MaximumSeconds)
{
    public bool IsRange => MinimumSeconds != MaximumSeconds;
}

public static class MethodDurations
{
    public const double MaximumSeconds = 7 * 24 * 60 * 60;
    private const string Number = @"(?:\d+(?:[.,]\d+)?|half|a|an|one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve|fifteen|twenty|thirty|forty|forty-five|sixty)";
    private static readonly Regex Duration = new(
        $@"(?<![\w.,])(?<min>{Number})(?:\s*(?:[-–—]|to)\s*(?<max>{Number}))?\s*(?:an?\s+)?(?<unit>hours?|hrs?|minutes?|mins?|seconds?|secs?)(?!\w)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    private static readonly Regex Join = new(@"^\s*(?:and\s*)?$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    public static IReadOnlyList<MethodDuration> Find(string instructions)
    {
        var found = new List<MethodDuration>();
        foreach (Match match in Duration.Matches(instructions))
        {
            var unit = match.Groups["unit"].Value.ToLowerInvariant();
            var factor = unit.StartsWith('h') ? 3600 : unit.StartsWith('m') ? 60 : 1;
            var minimum = Value(match.Groups["min"].Value) * factor;
            var maximum = match.Groups["max"].Success ? Value(match.Groups["max"].Value) * factor : minimum;
            if (minimum <= 0 || maximum < minimum || maximum > MaximumSeconds) continue;
            var item = new MethodDuration(match.Index, match.Length, match.Value, minimum, maximum);
            if (found.LastOrDefault() is { } previous && !previous.IsRange && !item.IsRange &&
                Join.IsMatch(instructions[(previous.Start + previous.Length)..item.Start]) &&
                previous.MinimumSeconds + item.MinimumSeconds <= MaximumSeconds)
            {
                var length = item.Start + item.Length - previous.Start;
                found[^1] = previous with
                {
                    Length = length, Text = instructions.Substring(previous.Start, length),
                    MinimumSeconds = previous.MinimumSeconds + item.MinimumSeconds,
                    MaximumSeconds = previous.MaximumSeconds + item.MaximumSeconds
                };
            }
            else found.Add(item);
        }
        return found;
    }

    private static double Value(string value) => value.ToLowerInvariant() switch
    {
        "half" => .5, "a" or "an" or "one" => 1, "two" => 2, "three" => 3, "four" => 4,
        "five" => 5, "six" => 6, "seven" => 7, "eight" => 8, "nine" => 9, "ten" => 10,
        "eleven" => 11, "twelve" => 12, "fifteen" => 15, "twenty" => 20, "thirty" => 30,
        "forty" => 40, "forty-five" => 45, "sixty" => 60,
        _ => double.Parse(value.Replace(',', '.'), CultureInfo.InvariantCulture)
    };
}
