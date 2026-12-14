using System.ComponentModel.DataAnnotations;
using TelecomServiceOrders.Api.DTOs;
using Xunit;

namespace TelecomServiceOrders.Tests.UnitTests;

public class CustomerValidationTests
{
    [Fact]
    public void ValidCustomer_PassesValidation()
    {
        var customer = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = "Smith",
            Email = "john@example.com",
            PhoneNumber = "4055550123"
        };

        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            customer,
            new ValidationContext(customer),
            results,
            true);

        Assert.True(isValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid-email")]
    [InlineData("john")]
    public void InvalidEmail_FailsValidation(string email)
    {
        var customer = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = "Smith",
            Email = email,
            PhoneNumber = "4055550123"
        };

        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            customer,
            new ValidationContext(customer),
            results,
            true);

        Assert.False(isValid);

        Assert.Contains(results, result =>
            result.MemberNames.Contains(
                nameof(CreateCustomerDto.Email)));
    }

    [Fact]
    public void MissingFirstName_FailsValidation()
    {
        var customer = new CreateCustomerDto
        {
            FirstName = "",
            LastName = "Smith",
            Email = "john@example.com",
            PhoneNumber = "4055550123"
        };

        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            customer,
            new ValidationContext(customer),
            results,
            true);

        Assert.False(isValid);
    }
}