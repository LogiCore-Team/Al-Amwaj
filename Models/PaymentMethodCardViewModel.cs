using AlAmwaj.Services;

namespace AlAmwaj.Models;

public sealed record PaymentMethodCardViewModel(
    PaymentMethodPresentation PaymentMethod,
    string? StateDescription = null,
    string StateKind = "pending");
