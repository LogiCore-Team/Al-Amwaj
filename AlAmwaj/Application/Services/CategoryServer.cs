using Microsoft.EntityFrameworkCore;
using AlAmwaj.Models;
namespace AlAmwaj.Application.Services{
    public class CategoryServer
    {
        private readonly NeondbContext _context;
        public CategoryServer(NeondbContext context)
        {
            _context = context;
        }

        public async Task<Category?> GetCategoryByID(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        }
    }
}

