using MaturaGenerator.Models;
using MaturaGenerator.Models.ViewModels;

namespace MaturaGenerator.Services;

public interface ITestTemplateService
{
    Task<List<TestTemplate>> GetAllAsync();
    Task<PagedResult<TestTemplate>> GetPagedAsync(ListFilterQuery filter);
    Task<TestTemplate?> GetByIdWithDetailsAsync(int id);
    Task<TestTemplateViewModel> CreateEmptyViewModelAsync();
    Task<TestTemplateViewModel?> GetForEditAsync(int id);
    Task<int> CreateAsync(TestTemplateViewModel model);
    Task<bool> UpdateAsync(int id, TestTemplateViewModel model);
    Task<bool> DeleteAsync(int id);
}
