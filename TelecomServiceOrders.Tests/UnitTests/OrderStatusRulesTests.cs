using TelecomServiceOrders.Api.Enums;
using TelecomServiceOrders.Api.Services;
using Xunit;

namespace TelecomServiceOrders.Tests.UnitTests;

public class OrderStatusRulesTests
{
    [Theory]
    [InlineData(OrderStatus.Scheduled,
        OrderStatus.InstallationCompleted)]
    [InlineData(OrderStatus.InstallationCompleted,
        OrderStatus.Active)]
    [InlineData(OrderStatus.Created,
        OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Scheduled,
        OrderStatus.Cancelled)]
    public void CanTransition_ValidTransition_ReturnsTrue(
        OrderStatus current,
        OrderStatus target)
    {
        var result = OrderStatusRules.CanTransition(
            current, target);

        Assert.True(result);
    }

    [Theory]
    [InlineData(OrderStatus.Created,
        OrderStatus.Active)]
    [InlineData(OrderStatus.Scheduled,
        OrderStatus.Active)]
    [InlineData(OrderStatus.Cancelled,
        OrderStatus.Active)]
    [InlineData(OrderStatus.Active,
        OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Created,
        OrderStatus.InstallationCompleted)]
    [InlineData(OrderStatus.Active,
        OrderStatus.InstallationCompleted)]
    [InlineData(OrderStatus.Cancelled,
        OrderStatus.InstallationCompleted)]
    public void CanTransition_InvalidTransition_ReturnsFalse(
        OrderStatus current,
        OrderStatus target)
    {
        var result = OrderStatusRules.CanTransition(
            current, target);

        Assert.False(result);
    }
}