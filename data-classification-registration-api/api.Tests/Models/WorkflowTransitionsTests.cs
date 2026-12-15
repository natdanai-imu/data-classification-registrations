using api.Models;
using FluentAssertions;
using Xunit;

namespace api.Tests.Models
{
    public class WorkflowTransitionsTests
    {
        [Theory]
        [InlineData("MA01", "CK01", true)]  // Maker draft -> Submit
        [InlineData("MA02", "CK01", true)]  // Maker returned from Checker -> Resubmit
        [InlineData("MA03", "CK01", true)]  // Maker returned from BU Head -> Resubmit
        [InlineData("CK03", "CK01", true)]  // Resubmit
        [InlineData("CK01", "BU01", true)]  // Checker Approve -> BU Head queue
        [InlineData("CK01", "CK02", true)]  // Checker Reject
        [InlineData("CK01", "MA02", true)]  // Checker Return to Maker
        [InlineData("BU01", "BU02", true)]  // BU Head Approve -> Officially in Inventory
        [InlineData("BU01", "BU03", true)]  // BU Head Reject
        [InlineData("BU01", "MA03", true)]  // BU Head Return to Maker
        [InlineData("MA01", "BU02", false)] // Invalid: Maker skips Checker
        [InlineData("BU02", "MA01", false)] // Invalid: Already approved, cannot reset to draft directly
        [InlineData("MA01", "BU01", false)] // Invalid: Maker skips Checker
        [InlineData("", "CK01", false)]     // Invalid: Empty current status
        [InlineData("CK01", "", false)]     // Invalid: Empty target status
        public void IsValidTransition_ReturnsExpectedResult(string currentStatus, string targetStatus, bool expected)
        {
            // Act
            var result = WorkflowTransitions.IsValidTransition(currentStatus, targetStatus);

            // Assert
            result.Should().Be(expected);
        }
    }
}
