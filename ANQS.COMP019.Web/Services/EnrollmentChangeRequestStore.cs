using System.Text.Json;
using ANQS.COMP019.Web.Models;

namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Pure helper for validating Regular/Irregular enrollment selections and encoding/decoding
/// pending enrollment &amp; standing change requests stored in ASP.NET Identity's AspNetUserTokens table
/// (zero EF Core migrations required).
/// </summary>
public static class EnrollmentChangeRequestStore
{
    public const string LoginProvider = "KokuEnrollmentRequest";
    public const string TokenName = "PendingChange";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public sealed record PendingEnrollmentPayload(
        string Standing,
        List<string> Courses,
        DateTimeOffset RequestedAt);

    public sealed record EnrollmentSelectionValidationResult(
        bool IsValid,
        bool IsIrregular,
        HashSet<string> TargetCodes,
        string? ErrorField = null,
        string? ErrorMessage = null,
        bool ReconciledToRegular = false);

    public static string Serialize(PendingEnrollmentPayload payload) =>
        JsonSerializer.Serialize(payload, JsonOptions);

    public static bool TryDeserialize(string? value, out PendingEnrollmentPayload? payload)
    {
        payload = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<PendingEnrollmentPayload>(value, JsonOptions);
            if (parsed is null || string.IsNullOrWhiteSpace(parsed.Standing))
            {
                return false;
            }

            var normalizedStanding = string.Equals(
                parsed.Standing.Trim(),
                RegisterViewModel.Irregular,
                StringComparison.OrdinalIgnoreCase)
                ? RegisterViewModel.Irregular
                : RegisterViewModel.Regular;

            var cleanCourses = (parsed.Courses ?? [])
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim().ToUpperInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
                .ToList();

            payload = new PendingEnrollmentPayload(
                normalizedStanding,
                cleanCourses,
                parsed.RequestedAt);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static EnrollmentSelectionValidationResult ValidateSelection(
        string? enrollmentStatus,
        IEnumerable<string>? selectedSubjects,
        IReadOnlyList<string> availableCodes,
        bool isAdmin)
    {
        var isIrregular = string.Equals(
            enrollmentStatus?.Trim(),
            RegisterViewModel.Irregular,
            StringComparison.OrdinalIgnoreCase);

        var pickedSet = new HashSet<string>(
            (selectedSubjects ?? []).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()),
            StringComparer.OrdinalIgnoreCase);

        var matchedActive = availableCodes
            .Where(pickedSet.Contains)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (isIrregular)
        {
            if (availableCodes.Count > 0 && matchedActive.Count == 0)
            {
                return new EnrollmentSelectionValidationResult(
                    IsValid: false,
                    IsIrregular: true,
                    TargetCodes: matchedActive,
                    ErrorField: nameof(UpdateEnrollmentsViewModel.SelectedSubjects),
                    ErrorMessage: "Select at least one enrolled course.");
            }

            // Selecting every active course in the catalog reconciles standing to Regular (All Courses).
            if (availableCodes.Count > 0 && matchedActive.Count == availableCodes.Count)
            {
                return new EnrollmentSelectionValidationResult(
                    IsValid: true,
                    IsIrregular: false,
                    TargetCodes: availableCodes.ToHashSet(StringComparer.OrdinalIgnoreCase),
                    ReconciledToRegular: true);
            }

            return new EnrollmentSelectionValidationResult(
                IsValid: true,
                IsIrregular: true,
                TargetCodes: matchedActive);
        }

        // Regular (All Courses) Save Guard: block saving if any active course was unchecked/removed.
        if (availableCodes.Count > 0 && matchedActive.Count < availableCodes.Count)
        {
            var guardMessage = isAdmin
                ? "Regular (All Courses) standing includes all active courses. Switch to Irregular (Custom) standing to drop or select specific subjects."
                : "Regular (All Courses) standing includes all active courses. Switch to Irregular (Custom) standing and submit a change request for Class President approval to drop individual subjects.";

            return new EnrollmentSelectionValidationResult(
                IsValid: false,
                IsIrregular: false,
                TargetCodes: matchedActive,
                ErrorField: nameof(UpdateEnrollmentsViewModel.SelectedSubjects),
                ErrorMessage: guardMessage);
        }

        return new EnrollmentSelectionValidationResult(
            IsValid: true,
            IsIrregular: false,
            TargetCodes: availableCodes.ToHashSet(StringComparer.OrdinalIgnoreCase));
    }

    public static bool HasActualChange(
        string? currentStanding,
        IEnumerable<string> currentActiveCodes,
        string requestedStanding,
        IEnumerable<string> requestedActiveCodes)
    {
        var normalizedCurrent = string.Equals(
            currentStanding?.Trim(),
            RegisterViewModel.Irregular,
            StringComparison.OrdinalIgnoreCase)
            ? RegisterViewModel.Irregular
            : RegisterViewModel.Regular;

        var normalizedRequested = string.Equals(
            requestedStanding?.Trim(),
            RegisterViewModel.Irregular,
            StringComparison.OrdinalIgnoreCase)
            ? RegisterViewModel.Irregular
            : RegisterViewModel.Regular;

        if (!string.Equals(normalizedCurrent, normalizedRequested, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var currentSet = currentActiveCodes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var requestedSet = requestedActiveCodes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return !currentSet.SetEquals(requestedSet);
    }
}
