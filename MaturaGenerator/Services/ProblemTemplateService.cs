using MaturaGenerator.Data;
using MaturaGenerator.Models;
using MaturaGenerator.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace MaturaGenerator.Services;

public class ProblemTemplateService(MaturaDbContext context) : IProblemTemplateService
{
    public async Task<IEnumerable<ProblemTemplate>> GetAllTemplatesAsync()
    {
        return await context.ProblemTemplates
            .AsNoTracking()
            .Include(t => t.Groups)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }

    public async Task<PagedResult<ProblemTemplate>> GetPagedTemplatesAsync(ListFilterQuery filter)
    {
        var query = context.ProblemTemplates
            .AsNoTracking()
            .Include(t => t.Groups)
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

    public async Task<List<ProblemTemplate>> GetAllTemplatesWithDetailsAsync()
    {
        return await context.ProblemTemplates
            .AsNoTracking()
            .Include(t => t.Domains)
            .Include(t => t.Rules)
            .Include(t => t.AnswerRule)
            .OrderBy(t => t.Id)
            .ToListAsync();
    }

    public async Task<ProblemTemplate?> GetTemplateByIdAsync(int id)
    {
        return await context.ProblemTemplates
            .Include(t => t.Domains)
            .Include(t => t.Rules)
            .Include(t => t.AnswerRule)
            .Include(t => t.Groups)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<ProblemTemplateViewModel?> GetTemplateForEditAsync(int id)
    {
        var template = await GetTemplateByIdAsync(id);
        if (template == null) return null;

        return new ProblemTemplateViewModel
        {
            Id = template.Id,
            Title = template.Title,
            Statements = template.Statements.Count > 0
                ? template.Statements.ToList()
                : new List<string> { string.Empty },
            TargetGrade = template.TargetGrade,
            Domains = template.Domains.Select(DomainInputModel.FromDomainEntity).ToList(),
            Rules = template.Rules.Select(r => r.Expression).ToList(),
            AnswerRule = AnswersInputModel.FromAnswerEntity(template.AnswerRule),
            SelectedGroupIds = template.Groups.Select(g => g.Id).ToList()
        };
    }

    public async Task<int> CreateTemplateAsync(ProblemTemplateViewModel model)
    {
        var selectedGroupIds = model.SelectedGroupIds.Distinct().ToList();
        var groups = selectedGroupIds.Count > 0
            ? await context.ProblemGroups.Where(g => selectedGroupIds.Contains(g.Id)).ToListAsync()
            : new List<ProblemGroup>();

        var template = new ProblemTemplate
        {
            Title = model.Title,
            Statements = model.Statements
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .ToList(),
            TargetGrade = model.TargetGrade,
            CreatedAt = DateTime.UtcNow,
            Domains = model.Domains.Select(d => d.ToDomainEntity()).ToList(),
            Rules = model.Rules
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Select(r => new TemplateRule { Expression = r.Trim() })
                .ToList(),
            AnswerRule = model.AnswerRule.ToAnswerEntity(),
            Groups = groups
        };

        context.ProblemTemplates.Add(template);
        await context.SaveChangesAsync();
        return template.Id;
    }

    public async Task<bool> UpdateTemplateAsync(int id, ProblemTemplateViewModel model)
    {
        var existing = await context.ProblemTemplates
            .Include(t => t.Domains)
            .Include(t => t.Rules)
            .Include(t => t.AnswerRule)
            .Include(t => t.Groups)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (existing == null)
        {
            return false;
        }

        existing.Title = model.Title;
        existing.Statements = model.Statements
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .ToList();
        existing.TargetGrade = model.TargetGrade;

        existing.Domains.Clear();
        foreach (var d in model.Domains)
        {
            existing.Domains.Add(d.ToDomainEntity());
        }

        existing.Rules.Clear();
        foreach (var r in model.Rules.Where(r => !string.IsNullOrWhiteSpace(r)))
        {
            existing.Rules.Add(new TemplateRule { Expression = r.Trim() });
        }

        if (existing.AnswerRule != null)
        {
            context.AnswerRules.Remove(existing.AnswerRule);
        }

        existing.AnswerRule = model.AnswerRule.ToAnswerEntity();

        var selectedGroupIds = model.SelectedGroupIds.Distinct().ToList();
        var groups = selectedGroupIds.Count > 0
            ? await context.ProblemGroups.Where(g => selectedGroupIds.Contains(g.Id)).ToListAsync()
            : new List<ProblemGroup>();

        existing.Groups.Clear();
        foreach (var g in groups)
        {
            existing.Groups.Add(g);
        }

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteTemplateAsync(int id)
    {
        var template = await context.ProblemTemplates.FindAsync(id);
        if (template == null)
        {
            return false;
        }

        context.ProblemTemplates.Remove(template);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<int?> GetSampleTemplateIdAsync(int preferredId = 1)
    {
        var preferredExists = await context.ProblemTemplates
            .Where(t => t.Id == preferredId)
            .Select(t => (int?)t.Id)
            .FirstOrDefaultAsync();

        if (preferredExists.HasValue)
        {
            return preferredExists.Value;
        }

        return await context.ProblemTemplates
            .OrderBy(t => t.Id)
            .Select(t => (int?)t.Id)
            .FirstOrDefaultAsync();
    }
}
