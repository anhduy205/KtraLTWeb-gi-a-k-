namespace KtraLTWebMidterm.ViewModels;

public class CourseCatalogViewModel
{
    public string Search { get; set; } = string.Empty;

    public int CurrentPage { get; set; }

    public int TotalPages { get; set; }

    public int TotalItems { get; set; }

    public IReadOnlyList<CourseListItemViewModel> Courses { get; set; } = [];

    public bool HasPreviousPage => CurrentPage > 1;

    public bool HasNextPage => CurrentPage < TotalPages;
}
