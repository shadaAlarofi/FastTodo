using Microsoft.EntityFrameworkCore;

namespace FastTodo.Models.ViewModels
{
    /// <summary>صفحة واحدة من النتائج: التقطيع يتم في قاعدة البيانات لا في الذاكرة.</summary>
    public class PagedList<T>
    {
        public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
        public int Page { get; init; }
        public int TotalPages { get; init; }
        public int TotalCount { get; init; }

        public static async Task<PagedList<T>> CreateAsync(IQueryable<T> source, int page, int pageSize)
        {
            var count = await source.CountAsync();
            var pages = Math.Max(1, (int)Math.Ceiling(count / (double)pageSize));
            page = Math.Clamp(page, 1, pages);

            return new PagedList<T>
            {
                Items = await source.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(),
                Page = page,
                TotalPages = pages,
                TotalCount = count
            };
        }
    }
}
