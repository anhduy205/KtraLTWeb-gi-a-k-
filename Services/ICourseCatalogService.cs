using KtraLTWebMidterm.ViewModels;

namespace KtraLTWebMidterm.Services;

public interface ICourseCatalogService
{
    Task<CourseCatalogViewModel> GetCatalogAsync(string? userId, string? search, int page, int pageSize, CancellationToken cancellationToken = default);
}
