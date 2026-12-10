using EduHub.MiniApi.Rules;

namespace EduHub.MiniApi.Tests.Unit;

/// <summary>3.1: unit tests for the pure rules in RegistrationRules (no database, no HTTP).</summary>
public class RegistrationRulesTests
{
    // Example (given): one [Fact] written with the AAA pattern.
    [Fact]
    public void HasSeat_KhoaConCho_TraTrue()
    {
        // Arrange
        const int capacity = 30;
        const int active = 10;

        // Act
        var result = RegistrationRules.HasSeat(capacity, active);

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData(30, 29, true)]   // one seat left
    [InlineData(30, 30, false)]  // exactly full
    [InlineData(30, 31, false)]  // over capacity
    [InlineData(1, 0, true)]     // smallest course, still empty
    public void HasSeat_BienSucChua_TraDung(int capacity, int active, bool expected)
    {
        Assert.Equal(expected, RegistrationRules.HasSeat(capacity, active));
    }

    [Theory]
    [InlineData("pending", "confirmed")]
    [InlineData("pending", "cancelled")]
    [InlineData("confirmed", "cancelled")]
    public void CanChangeStatus_ChuyenHopLe_TraTrue(string from, string to)
    {
        Assert.True(RegistrationRules.CanChangeStatus(from, to));
    }

    [Theory]
    [InlineData("cancelled", "confirmed")] // cancelled is final
    [InlineData("cancelled", "cancelled")]
    [InlineData("confirmed", "pending")]   // no going back
    [InlineData("pending", "pending")]     // not a change
    public void CanChangeStatus_ChuyenKhongHopLe_TraFalse(string from, string to)
    {
        Assert.False(RegistrationRules.CanChangeStatus(from, to));
    }

    [Theory]
    [InlineData("confirmed", true)]
    [InlineData("cancelled", true)]
    [InlineData("Cancelled", false)] // wrong case
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidTargetStatus_GiaTriGuiLen_TraDung(string? status, bool expected)
    {
        Assert.Equal(expected, RegistrationRules.IsValidTargetStatus(status));
    }
}
