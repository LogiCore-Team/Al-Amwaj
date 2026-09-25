namespace AlAmwaj.Presentation.ViewModels.Storefront;

public class ViewModels
{
    public List<Category> Categories { get; set; } = [];
    public List<Product> NewArrivals { get; set; } = [];
    public List<Product> HeroSlides { get; set; } = [];
    public List<Product> BestSellingProducts { get; set; } = [];
    public List<string> Brands { get; set; } = [];
    public StoreSettings StoreSettings { get; set; } = new();
}

public sealed class HomeIndexViewModel : ViewModels {}


