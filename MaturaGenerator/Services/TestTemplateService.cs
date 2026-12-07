using MaturaGenerator.Data;
using MaturaGenerator.Models;
using MaturaGenerator.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace MaturaGenerator.Services;

public class TestTemplateService(
    MaturaDbContext context,
    IProblemGroupService groupService) : ITestTemplateService
{
    public async Task<List<TestTemplate>> GetAllAsync()
    {
        return await context.TestTemplates
            .AsNoTracking()
            .Include(t => t.Slots)
                .ThenInclude(s => s.ProblemGroup)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }

    public async Task<PagedResult<TestTemplate>> GetPagedAsync(ListFilterQuery filter)
    {
        var query = context.TestTemplates
            .AsNoTracking()
            .Include(t => t.Slots)
                .ThenInclude(s => s.ProblemGroup)
            .AsQueryable();

        var search = filter.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(t => t.Title.Contains(search));
        }

        if (filter.MinGrade.HasValue)
        {
            query = query.Where(t => t.TargetGrade >= filter.MinGrade.Value);
        }

        if (filter.MaxGrade.HasValue)
        {
            query = query.Where(t => t.TargetGrade <= filter.MaxGrade.Value);
        }

        return await query
            .OrderByDescending(t => t.CreatedAt)
            .ToPagedResultAsync(filter);
    }

    public async Task<TestTemplate?> GetByIdWithDetailsAsync(int id)
    {
        return await context.TestTemplates
            .AsNoTracking()
            .Include(t => t.Slots.OrderBy(s => s.OrderIndex))
                .ThenInclude(s => s.ProblemGroup)
                    .ThenInclude(g => g.Templates)
                        .ThenInclude(pt => pt.Domains)
            .Include(t => t.Slots)
                .ThenInclude(s => s.ProblemGroup)
                    .ThenInclude(g => g.Templates)
                        .ThenInclude(pt => pt.Rules)
            .Include(t => t.Slots)
                .ThenInclude(s => s.ProblemGroup)
                    .ThenInclude(g => g.Templates)
                        .ThenInclude(pt => pt.AnswerRule)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<TestTemplateViewModel> CreateEmptyViewModelAsync()
    {
        return new TestTemplateViewModel
        {
            AvailableGroups = await groupService.GetGroupSelectListAsync()
        };
    }

    public async Task<TestTemplateViewModel?> GetForEditAsync(int id)
    {
        var testTemplate = await context.TestTemplates
            .AsNoTracking()
            .Include(t => t.Slots.OrderBy(s => s.OrderIndex))
            .FirstOrDefaultAsync(t => t.Id == id);

        if (testTemplate == null) return null;

        return new TestTemplateViewModel
        {
            Id = testTemplate.Id,
            Title = testTemplate.Title,
            Description = testTemplate.Description,
            TargetGrade = testTemplate.TargetGrade,
            TimeLimitMinutes = testTemplate.TimeLimitMinutes,
            SelectedGroupIds = testTemplate.Slots.OrderBy(s => s.OrderIndex).Select(s => s.ProblemGroupId).ToList(),
            AvailableGroups = await groupService.GetGroupSelectListAsync()
        };
    }

    public async Task<int> CreateAsync(TestTemplateViewModel model)
    {
        var testTemplate = new TestTemplate
        {
            Title = model.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            TargetGrade = model.TargetGrade,
            TimeLimitMinutes = model.TimeLimitMinutes,
            CreatedAt = DateTime.UtcNow,
            Slots = BuildSlots(model.SelectedGroupIds)
        };

        context.TestTemplates.Add(testTemplate);
        await context.SaveChangesAsync();
        return testTemplate.Id;
    }

    public async Task<bool> UpdateAsync(int id, TestTemplateViewModel model)
    {
        var existing = await context.TestTemplates
            .Include(t => t.Slots)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (existing == null) return false;

        existing.Title = model.Title.Trim();
        existing.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        existing.TargetGrade = model.TargetGrade;
        existing.TimeLimitMinutes = model.TimeLimitMinutes;

        existing.Slots.Clear();
        foreach (var slot in BuildSlots(model.SelectedGroupIds))
        {
            existing.Slots.Add(slot);
        }

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var testTemplate = await context.TestTemplates.FindAsync(id);
        if (testTemplate == null) return false;

        context.TestTemplates.Remove(testTemplate);
        await context.SaveChangesAsync();
        return true;
    }

    private static List<TestSlot> BuildSlots(List<int> selectedGroupIds)
    {
        var slots = new List<TestSlot>();
        for (int i = 0; i < selectedGroupIds.Count; i++)
        {
            if (selectedGroupIds[i] <= 0) continue;
            slots.Add(new TestSlot
            {
                OrderIndex = slots.Count,
                ProblemGroupId = selectedGroupIds[i]
            });
        }
        return slots;
    }
}
