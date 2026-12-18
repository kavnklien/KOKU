using ANQS.COMP019.Web.Models;

namespace ANQS.COMP019.Tests;

[TestFixture]
public class RosterMemberTests
{
    [Test]
    public void RoleLabel_WhenRoleIsAdmin_ReturnsAdmin()
    {
        // Arrange
        var member = new RosterMember
        {
            FirstName = "Kavin Klien",
            LastName = "Quinto",
            Role = UserRole.Admin
        };

        // Act
        var label = member.RoleLabel;

        // Assert
        Assert.That(label, Is.EqualTo("Admin"));
    }

    [Test]
    public void RoleLabel_WhenRoleIsStudent_ReturnsStudent()
    {
        // Arrange
        var member = new RosterMember
        {
            FirstName = "Patricia Anne",
            LastName = "Lim",
            Role = UserRole.Student
        };

        // Act
        var label = member.RoleLabel;

        // Assert
        Assert.That(label, Is.EqualTo("Student"));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void RoleLabel_WhenOfficerHasNullOrWhitespacePosition_ReturnsClassOfficer(string? position)
    {
        // Arrange
        var member = new RosterMember
        {
            FirstName = "Maria",
            LastName = "Santos",
            Role = UserRole.Officer,
            OfficerPosition = position
        };

        // Act
        var label = member.RoleLabel;

        // Assert
        Assert.That(label, Is.EqualTo("Class Officer"));
    }

    [TestCase("KOKU Developer")]
    [TestCase("Vice President")]
    public void RoleLabel_WhenOfficerHasAssignedPosition_ReturnsAssignedPosition(string position)
    {
        // Arrange
        var member = new RosterMember
        {
            FirstName = "John",
            LastName = "Reyes",
            Role = UserRole.Officer,
            OfficerPosition = position
        };

        // Act
        var label = member.RoleLabel;

        // Assert
        Assert.That(label, Is.EqualTo(position));
    }

    [Test]
    public void OfficerPositions_ContainsKokuDeveloperAndClassOfficer()
    {
        // Arrange
        var positions = RosterViewModel.OfficerPositions;

        // Act
        var hasKokuDeveloper = positions.Contains("KOKU Developer");
        var hasDefaultOfficer = positions.Contains("Class Officer");

        // Assert
        Assert.That(hasKokuDeveloper, Is.True);
        Assert.That(hasDefaultOfficer, Is.True);
    }
}
