namespace AlAmwaj.Models
{
    public interface IVisitService
    {
        Task SaveVisitAsync(HttpContext context,string name);
    }
}
