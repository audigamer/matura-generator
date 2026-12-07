using MaturaGenerator.Models;
using MaturaGenerator.Models.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MaturaGenerator.Services;

public interface IProblemGroupService
{
    Task<List<ProblemGroup>> GetAllGroupsAsync();
    Task<PagedResult<ProblemGroup>> GetPagedGroupsAsync(ListFilterQuery filter);
    Task<ProblemGroup?> GetGroupByIdAsync(int id);
    Task<ProblemTemplate?> PickRandomTemplateAsync(int groupId);
    Task<ProblemGroupViewModel> CreateEmptyViewModelAsync();
    Task<ProblemGroupViewModel?> GetGroupForEditAsync(int id);
    Task<List<SelectListItem>> GetGroupSelectListAsync();
    Task<int> CreateGroupAsync(ProblemGroupViewModel model);
    Task<bool> UpdateGroupAsync(int id, ProblemGroupViewModel model);
    Task<bool> DeleteGroupAsync(int id);
}
