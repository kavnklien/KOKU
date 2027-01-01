using System.ComponentModel.DataAnnotations;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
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

    [TestCase("REMOVED", false, true)]
    [TestCase("removed", false, true)]
    [TestCase("REJECTED", false, true)]
    [TestCase("ACTIVE", true, false)]
    [TestCase("PENDING", false, false)]
    [TestCase("REMOVED", true, false)]
    public void CanReRegisterAccount_AllowsOnlyUnapprovedRemovedOrRejectedUsers(
        string status,
        bool isApproved,
        bool expected)
    {
        // Arrange
        var user = new ApplicationUser
        {
            StudentID = "0000-00009-MN-0",
            AccountStatus = status,
            IsApproved = isApproved
        };

        // Act
        var allowed = AccountService.CanReRegisterAccount(user);

        // Assert
        Assert.That(allowed, Is.EqualTo(expected));
    }

    [Test]
    public void ResetUserForReRegistration_ClearsPreviousStateAndRequiresFreshAdminApproval()
    {
        // Arrange
        var removedUser = new ApplicationUser
        {
            StudentID = "0000-00009-MN-0",
            FirstName = "Old",
            LastName = "Name",
            EnrollmentStatus = RegisterViewModel.Regular,
            AccountStatus = "REMOVED",
            IsApproved = false,
            MustChangePassword = true,
            OfficerPosition = "Secretary",
            PendingStudentNumber = "0000-00010-MN-0",
            PendingStudentNumberRequestedAt = DateTimeOffset.UtcNow.AddDays(-2),
            PendingPasswordHash = "stale-hash",
            PendingPasswordRequestedAt = DateTimeOffset.UtcNow.AddDays(-1),
            LastLoginAt = DateTimeOffset.UtcNow.AddDays(-3),
            LoginCount = 5,
            LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(5),
            AccessFailedCount = 4,
            PasswordHash = "old-hash"
        };

        var model = new RegisterViewModel
        {
            FirstName = "Sample",
            LastName = "Returning",
            StudentNumber = "0000-00009-MN-0",
            EnrollmentStatus = RegisterViewModel.Irregular
        };

        // Act
        AccountService.ResetUserForReRegistration(removedUser, model, model.StudentNumber, "fresh-hash");

        // Assert
        Assert.That(removedUser.AccountStatus, Is.EqualTo("PENDING"));
        Assert.That(removedUser.IsApproved, Is.False);
        Assert.That(removedUser.FirstName, Is.EqualTo("Sample"));
        Assert.That(removedUser.LastName, Is.EqualTo("Returning"));
        Assert.That(removedUser.EnrollmentStatus, Is.EqualTo(RegisterViewModel.Irregular));
        Assert.That(removedUser.MustChangePassword, Is.False);
        Assert.That(removedUser.OfficerPosition, Is.Null);
        Assert.That(removedUser.PendingStudentNumber, Is.Null);
        Assert.That(removedUser.PendingStudentNumberRequestedAt, Is.Null);
        Assert.That(removedUser.PendingPasswordHash, Is.Null);
        Assert.That(removedUser.PendingPasswordRequestedAt, Is.Null);
        Assert.That(removedUser.LastLoginAt, Is.Null);
        Assert.That(removedUser.LoginCount, Is.Zero);
        Assert.That(removedUser.LockoutEnd, Is.Null);
        Assert.That(removedUser.AccessFailedCount, Is.Zero);
        Assert.That(removedUser.PasswordHash, Is.EqualTo("fresh-hash"));
    }
}
