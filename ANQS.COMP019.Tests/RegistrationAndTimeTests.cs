using System.ComponentModel.DataAnnotations;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Services;

namespace ANQS.COMP019.Tests;

[TestFixture]
public class RegistrationAndTimeTests
{
    [Test]
    public void StudentNumber_WhenGivenLowercaseWithSpaces_TrimsUppercasesAndPassesValidation()
    {
        // Arrange
        var model = new RegisterViewModel
        {
            StudentNumber = "  2025-01037-mn-0 "
        };
        var results = new List<ValidationResult>();
        var context = new ValidationContext(model)
        {
            MemberName = nameof(RegisterViewModel.StudentNumber)
        };

        // Act
        var isValid = Validator.TryValidateProperty(model.StudentNumber, context, results);

        // Assert
        Assert.That(model.StudentNumber, Is.EqualTo("2025-01037-MN-0"));
        Assert.That(isValid, Is.True);
        Assert.That(results, Is.Empty);
    }

    [Test]
    public void StudentNumber_WhenFormatIsInvalid_FailsValidation()
    {
        // Arrange
        var model = new RegisterViewModel
        {
            StudentNumber = "2025-1037-MN-0"
        };
        var results = new List<ValidationResult>();
        var context = new ValidationContext(model)
        {
            MemberName = nameof(RegisterViewModel.StudentNumber)
        };

        // Act
        var isValid = Validator.TryValidateProperty(model.StudentNumber, context, results);

        // Assert
        Assert.That(isValid, Is.False);
        Assert.That(results, Is.Not.Empty);
    }

    [Test]
    public void PasswordRulesAttribute_WhenMissingNumberOrSymbol_FailsValidation()
    {
        // Arrange
        var attribute = new PasswordRulesAttribute();
        var context = new ValidationContext(new RegisterViewModel());

        // Act
        var missingSymbolResult = attribute.GetValidationResult("StrongPass", context);
        var validResult = attribute.GetValidationResult("StrongPass1", context);

        // Assert
        Assert.That(missingSymbolResult, Is.Not.EqualTo(ValidationResult.Success));
        Assert.That(validResult, Is.EqualTo(ValidationResult.Success));
    }

    [Test]
    public void KokuTime_ToManila_ConvertsUtcTimestampToUtcPlus8()
    {
        // Arrange
        var utcTime = new DateTime(2026, 12, 18, 0, 30, 0, DateTimeKind.Utc);

        // Act
        var manilaTime = KokuTime.ToManila(utcTime);

        // Assert
        Assert.That(manilaTime, Is.EqualTo(new DateTime(2026, 12, 18, 8, 30, 0)));
    }

    [Test]
    public void KokuTime_ConvertManilaLocalToUtc_ConvertsUnspecifiedManilaTimeToUtc()
    {
        // Arrange
        var manilaLocal = new DateTime(2026, 12, 18, 17, 0, 0, DateTimeKind.Unspecified);

        // Act
        var utcResult = KokuTime.ConvertManilaLocalToUtc(manilaLocal);

        // Assert
        Assert.That(utcResult.Kind, Is.EqualTo(DateTimeKind.Utc));
        Assert.That(utcResult, Is.EqualTo(new DateTime(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc)));
    }
}
