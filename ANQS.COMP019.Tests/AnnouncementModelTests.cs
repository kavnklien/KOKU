using System.ComponentModel.DataAnnotations;
using ANQS.COMP019.Web.Models;

namespace ANQS.COMP019.Tests;

[TestFixture]
public class AnnouncementModelTests
{
    private static readonly DateTimeOffset ReferenceNow =
        new(2026, 12, 18, 17, 0, 0, TimeSpan.FromHours(8));

    [Test]
    public void IsExpired_WhenExpiresAtIsNull_ReturnsFalse()
    {
        // Arrange
        var item = new AnnouncementBoardItem
        {
            Title = "General Assembly",
            ExpiresAt = null
        };

        // Act
        var expired = item.IsExpired(ReferenceNow);

        // Assert
        Assert.That(expired, Is.False);
    }

    [Test]
    public void IsExpired_WhenExpiresAtIsInThePast_ReturnsTrue()
    {
        // Arrange
        var item = new AnnouncementBoardItem
        {
            Title = "Past Reminder",
            ExpiresAt = ReferenceNow.AddMinutes(-1)
        };

        // Act
        var expired = item.IsExpired(ReferenceNow);

        // Assert
        Assert.That(expired, Is.True);
    }

    [Test]
    public void IsExpired_WhenExpiresAtEqualsCurrentTime_ReturnsTrue()
    {
        // Arrange
        var item = new AnnouncementBoardItem
        {
            Title = "Exact Boundary Reminder",
            ExpiresAt = ReferenceNow
        };

        // Act
        var expired = item.IsExpired(ReferenceNow);

        // Assert
        Assert.That(expired, Is.True);
    }

    [Test]
    public void IsExpired_WhenExpiresAtIsInTheFuture_ReturnsFalse()
    {
        // Arrange
        var item = new AnnouncementBoardItem
        {
            Title = "Upcoming Exam Notice",
            ExpiresAt = ReferenceNow.AddHours(6)
        };

        // Act
        var expired = item.IsExpired(ReferenceNow);

        // Assert
        Assert.That(expired, Is.False);
    }

    [Test]
    public void AnnouncementInputModel_WhenValid_PassesValidation()
    {
        // Arrange
        var input = new AnnouncementInputModel
        {
            Title = "Final Project Presentation Schedule",
            Tag = "COMP 019",
            Body = "Please submit your final deck before 5:00 PM.",
            Priority = "Urgent",
            IsPinned = true
        };
        var results = new List<ValidationResult>();

        // Act
        var isValid = Validator.TryValidateObject(
            input,
            new ValidationContext(input),
            results,
            validateAllProperties: true);

        // Assert
        Assert.That(isValid, Is.True);
        Assert.That(results, Is.Empty);
    }

    [Test]
    public void AnnouncementInputModel_WhenTitleIsEmpty_FailsValidation()
    {
        // Arrange
        var input = new AnnouncementInputModel
        {
            Title = string.Empty,
            Tag = "General",
            Body = "Body text is present.",
            Priority = "Normal"
        };
        var results = new List<ValidationResult>();

        // Act
        var isValid = Validator.TryValidateObject(
            input,
            new ValidationContext(input),
            results,
            validateAllProperties: true);

        // Assert
        Assert.That(isValid, Is.False);
        Assert.That(results.Any(r => r.MemberNames.Contains(nameof(AnnouncementInputModel.Title))), Is.True);
    }

    [Test]
    public void AnnouncementInputModel_WhenTitleExceeds150Characters_FailsValidation()
    {
        // Arrange
        var input = new AnnouncementInputModel
        {
            Title = new string('A', 151),
            Tag = "General",
            Body = "Body text is present.",
            Priority = "Normal"
        };
        var results = new List<ValidationResult>();

        // Act
        var isValid = Validator.TryValidateObject(
            input,
            new ValidationContext(input),
            results,
            validateAllProperties: true);

        // Assert
        Assert.That(isValid, Is.False);
        Assert.That(results.Any(r => r.MemberNames.Contains(nameof(AnnouncementInputModel.Title))), Is.True);
    }

    [Test]
    public void AnnouncementInputModel_WhenBodyIsEmpty_FailsValidation()
    {
        // Arrange
        var input = new AnnouncementInputModel
        {
            Title = "Valid Title",
            Tag = "General",
            Body = string.Empty,
            Priority = "Normal"
        };
        var results = new List<ValidationResult>();

        // Act
        var isValid = Validator.TryValidateObject(
            input,
            new ValidationContext(input),
            results,
            validateAllProperties: true);

        // Assert
        Assert.That(isValid, Is.False);
        Assert.That(results.Any(r => r.MemberNames.Contains(nameof(AnnouncementInputModel.Body))), Is.True);
    }
}
