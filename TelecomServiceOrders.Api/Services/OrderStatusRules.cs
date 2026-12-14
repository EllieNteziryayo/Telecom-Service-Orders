using TelecomServiceOrders.Api.Enums;

namespace TelecomServiceOrders.Api.Services;

public static class OrderStatusRules
{
    public static bool CanTransition(
        OrderStatus currentStatus,
        OrderStatus newStatus)
    {
        return newStatus switch
        {
            OrderStatus.InstallationCompleted =>
                currentStatus == OrderStatus.Scheduled,

            OrderStatus.Active =>
                currentStatus == OrderStatus.InstallationCompleted,

            OrderStatus.Cancelled =>
                currentStatus == OrderStatus.Created ||
                currentStatus == OrderStatus.Scheduled,

            _ => false
        };
    }
}