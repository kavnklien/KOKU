using System.Text.RegularExpressions;
using ANQS.COMP019.Web.Models.Entities;

namespace ANQS.COMP019.Web.Models;

/// <summary>
/// Builds short, human-readable URL slugs for course folder share links (e.g. "bscs-2-5-1s26").
/// Folder resolution always keys strictly on ShareToken, so renaming a folder never breaks shared links.
/// </summary>
public static partial class CourseFolderSlug
{
    public static string Build(CourseFolder folder) =>
        Build(folder.SectionName, folder.AcademicYear, folder.Semester);

    public static string Build(string? sectionName, string? academicYear, string? semester)
    {
        var sectionSlug = Slugify(sectionName);
        if (string.IsNullOrEmpty(sectionSlug))
        {
            sectionSlug = "section";
        }

        var semCode = MapSemesterCode(semester);
        var yearSuffix = ExtractStartYearTwoDigits(academicYear);
        var termSuffix = $"{semCode}{yearSuffix}";

        return string.IsNullOrEmpty(termSuffix)
            ? sectionSlug
            : $"{sectionSlug}-{termSuffix}";
    }

    private static string MapSemesterCode(string? semester)
    {
        var s = semester?.Trim() ?? string.Empty;
        if (s.Length == 0)
        {
            return string.Empty;
        }

        if (s.Equals("1st Semester", StringComparison.OrdinalIgnoreCase) || s.StartsWith("1", StringComparison.Ordinal))
        {
            return "1s";
        }

        if (s.Equals("2nd Semester", StringComparison.OrdinalIgnoreCase) || s.StartsWith("2", StringComparison.Ordinal))
        {
            return "2s";
        }

        if (s.Contains("summer", StringComparison.OrdinalIgnoreCase))
        {
            return "su";
        }

        var fallback = Slugify(s);
        return fallback.Length > 6 ? fallback[..6].TrimEnd('-') : fallback;
    }

    private static string ExtractStartYearTwoDigits(string? academicYear)
    {
        if (string.IsNullOrWhiteSpace(academicYear))
        {
            return string.Empty;
        }

        var fourDigit = FourDigitYearRegex().Match(academicYear);
        if (fourDigit.Success)
        {
            return fourDigit.Value[2..4];
        }

        var twoDigit = TwoDigitRegex().Match(academicYear);
        return twoDigit.Success ? twoDigit.Value : string.Empty;
    }

    private static string Slugify(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var cleaned = NonAlphanumericRegex().Replace(value.Trim().ToLowerInvariant(), "-").Trim('-');
        return cleaned;
    }

    [GeneratedRegex(@"[^a-z0-9]+")]
    private static partial Regex NonAlphanumericRegex();

    [GeneratedRegex(@"\d{4}")]
    private static partial Regex FourDigitYearRegex();

    [GeneratedRegex(@"\d{2}")]
    private static partial Regex TwoDigitRegex();
}
