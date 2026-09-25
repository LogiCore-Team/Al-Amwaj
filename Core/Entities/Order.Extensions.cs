using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
namespace AlAmwaj.Core.Entities;

public partial class Order
{
    [NotMapped]
    public UserSite? User { get; set; }
}

public static class OrderRevenueExtensions
{
    public static readonly string[] RevenueEligibleStatuses = ["Paid", "Processed", "Shipped", "Delivered"];

    public static IQueryable<Order> WhereRevenueEligible(this IQueryable<Order> query)
    {
        return query.Where(o =>
            o.Stockdeducted &&
            (o.Status == "Paid" || o.Status == "Processed" || o.Status == "Shipped" || o.Status == "Delivered"));
    }
}

