using AlAmwaj.Services;
namespace AlAmwaj.Presentation.ViewModels.Storefront;

public sealed record PaymentMethodCardViewModel(
    PaymentMethodPresentation PaymentMethod,
    string? StateDescription = null,
    string StateKind = "pending");

