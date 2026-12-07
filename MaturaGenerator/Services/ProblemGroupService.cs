using MaturaGenerator.Data;
using MaturaGenerator.Models;
using MaturaGenerator.Models.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MaturaGenerator.Services;

public class ProblemGroupService(MaturaDbContext context) : IProblemGroupService
{
    public async Task<List<ProblemGroup>> GetAllGroupsAsync()
    {
        return await context.ProblemGroups
            .AsNoTracking()
            .Include(g => g.Templates)
            .OrderBy(g => g.TargetGrade)
            .ThenBy(g => g.Name)
            .ToListAsync();
    }

    public async Task<PagedResult<ProblemGroup>> GetPagedGroupsAsync(ListFilterQuery filter)
    {
        var query = context.ProblemGroups
            .AsNoTracking()
            .Include(g => g.Templates)
            .AsQueryable();

        var search = filter.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(g => g.Name.Contains(search));
        }

        if (filter.MinGrade.HasValue)
        {
            query = query.Where(g => g.TargetGrade >= filter.MinGrade.Value);
        }

        if (filter.MaxGrade.HasValue)
        {
            query = query.Where(g => g.TargetGrade <= filter.MaxGrade.Value);
        }

        return await query
            .OrderBy(g => g.TargetGrade)
            .ThenBy(g => g.Name)
            .ToPagedResultAsync(filter);
    }

    public async Task<ProblemGroup?> GetGroupByIdAsync(int id)
    {
        return await context.ProblemGroups
            .Include(g => g.Templates)
                .ThenInclude(t => t.Domains)
            .Include(g => g.Templates)
                .ThenInclude(t => t.Rules)
            .Include(g => g.Templates)
                .ThenInclude(t => t.AnswerRule)
            .FirstOrDefaultAsync(g => g.Id == id);
    }

    public async Task<ProblemTemplate?> PickRandomTemplateAsync(int groupId)
    {
        var group = await GetGroupByIdAsync(groupId);
        if (group == null || group.Templates.Count == 0)
        {
            return null;
        }

        var templates = group.Templates.ToList();
        return templates[Random.Shared.Next(templates.Count)];
    }

    public async Task<ProblemGroupViewModel> CreateEmptyViewModelAsync()
    {
        return new ProblemGroupViewModel
        {
            AvailableTemplates = await GetTemplateSelectListAsync()
        };
    }

    public async Task<ProblemGroupViewModel?> GetGroupForEditAsync(int id)
    {
        var group = await context.ProblemGroups
            .AsNoTracking()
            .Include(g => g.Templates)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (group == null) return null;

        return new ProblemGroupViewModel
        {
            Id = group.Id,
            Name = group.Name,
            Description = group.Description,
            TargetGrade = group.TargetGrade,
            SelectedTemplateIds = group.Templates.Select(t => t.Id).ToList(),
            AvailableTemplates = await GetTemplateSelectListAsync()
        };
    }

    public async Task<List<SelectListItem>> GetGroupSelectListAsync()
    {
        return await context.ProblemGroups
            .AsNoTracking()
            .OrderBy(g => g.TargetGrade)
            .ThenBy(g => g.Name)
            .Select(g => new SelectListItem
            {
                Value = g.Id.ToString(),
                Text = $"{g.Name} ({g.TargetGrade} клас)"
            })
            .ToListAsync();
    }

    public async Task<int> CreateGroupAsync(ProblemGroupViewModel model)
    {
        var selectedIds = model.SelectedTemplateIds.Distinct().ToList();
        var templates = selectedIds.Count > 0
            ? await context.ProblemTemplates.Where(t => selectedIds.Contains(t.Id)).ToListAsync()
            : new List<ProblemTemplate>();

        var group = new ProblemGroup
        {
            Name = model.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            TargetGrade = model.TargetGrade,
            CreatedAt = DateTime.UtcNow,
            Templates = templates
        };

        context.ProblemGroups.Add(group);
        await context.SaveChangesAsync();
        return group.Id;
    }

    public async Task<bool> UpdateGroupAsync(int id, ProblemGroupViewModel model)
    {
        var existing = await context.ProblemGroups
            .Include(g => g.Templates)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (existing == null) return false;

        existing.Name = model.Name.Trim();
        existing.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        existing.TargetGrade = model.TargetGrade;

        var selectedIds = model.SelectedTemplateIds.Distinct().ToList();
        var templates = selectedIds.Count > 0
            ? await context.ProblemTemplates.Where(t => selectedIds.Contains(t.Id)).ToListAsync()
            : new List<ProblemTemplate>();

        existing.Templates.Clear();
        foreach (var t in templates)
        {
            existing.Templates.Add(t);
        }

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteGroupAsync(int id)
    {
        var group = await context.ProblemGroups.FindAsync(id);
        if (group == null) return false;

        context.ProblemGroups.Remove(group);
        await context.SaveChangesAsync();
        return true;
    }

    private async Task<List<SelectListItem>> GetTemplateSelectListAsync()
    {
        return await context.ProblemTemplates
            .AsNoTracking()
            .OrderBy(t => t.TargetGrade)
            .ThenBy(t => t.Title)
            .Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = $"{t.Title} ({t.TargetGrade} клас)"
            })
            .ToListAsync();
    }
}
