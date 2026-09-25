namespace AlAmwaj.Core.Interfaces{
    public interface IVisitService
    {
        Task SaveVisitAsync(HttpContext context,string name);
    }
}

