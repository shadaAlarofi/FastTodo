namespace FastTodo.Models.ViewModels
{
    public record PagerViewModel(int Page, int TotalPages, string Action, Func<int, Dictionary<string, string>> Route);
}
