using MaturaGenerator.Models;
using MaturaGenerator.Models.ViewModels;
using MaturaGenerator.Services;
using MaturaGenerator.Tests.Helpers;

namespace MaturaGenerator.Tests.Services;

public class TestTemplateServiceTests
{
    [Fact]
    public async Task Create_GetForEdit_Update_Delete_Lifecycle()
    {
        await using var context = TestDbContextFactory.Create();
        var g1 = new ProblemGroup { Name = "G1", TargetGrade = 7 };
        var g2 = new ProblemGroup { Name = "G2", TargetGrade = 7 };
        context.ProblemGroups.AddRange(g1, g2);
        await context.SaveChangesAsync();

        var groupService = new ProblemGroupService(context);
        var service = new TestTemplateService(context, groupService);

        var id = await service.CreateAsync(new TestTemplateViewModel
        {
            Title = "Пробен тест 7 клас",
            Description = "Описание",
            TargetGrade = 7,
            TimeLimitMinutes = 30,
            SelectedGroupIds = [g1.Id, g2.Id]
        });

        var editVm = await service.GetForEditAsync(id);
        Assert.NotNull(editVm);
        Assert.Equal("Пробен тест 7 клас", editVm.Title);
        Assert.Equal([g1.Id, g2.Id], editVm.SelectedGroupIds);

        var updated = await service.UpdateAsync(id, new TestTemplateViewModel
        {
            Id = id,
            Title = "Актуализиран тест",
            TargetGrade = 12,
            TimeLimitMinutes = 45,
            SelectedGroupIds = [g2.Id]
        });

        Assert.True(updated);
        var reloaded = await service.GetByIdWithDetailsAsync(id);
        Assert.NotNull(reloaded);
        Assert.Equal("Актуализиран тест", reloaded.Title);
        Assert.Equal(12, reloaded.TargetGrade);
        Assert.Single(reloaded.Slots);
        Assert.Equal(g2.Id, reloaded.Slots.First().ProblemGroupId);

        Assert.True(await service.DeleteAsync(id));
        Assert.False(await service.DeleteAsync(id));
        Assert.Null(await service.GetByIdWithDetailsAsync(id));
    }

    [Fact]
    public async Task GetPagedAsync_PaginatesAt20AndFiltersByTitleAndGrade()
    {
        await using var context = TestDbContextFactory.Create();
        for (int i = 1; i <= 22; i++)
        {
            context.TestTemplates.Add(new TestTemplate
            {
                Title = i <= 3 ? $"НВО {i}" : $"ДЗИ {i}",
                TargetGrade = i <= 3 ? 7 : 12,
                TimeLimitMinutes = 20
            });
        }
        await context.SaveChangesAsync();

        var service = new TestTemplateService(context, new ProblemGroupService(context));

        var page1 = await service.GetPagedAsync(new ListFilterQuery { Page = 1 });
        var page2 = await service.GetPagedAsync(new ListFilterQuery { Page = 2 });

        Assert.Equal(22, page1.TotalCount);
        Assert.Equal(20, page1.Items.Count);
        Assert.Equal(2, page2.Items.Count);

        var filtered = await service.GetPagedAsync(new ListFilterQuery
        {
            Search = "НВО",
            MinGrade = 5,
            MaxGrade = 8
        });

        Assert.Equal(3, filtered.TotalCount);
        Assert.All(filtered.Items, t =>
        {
            Assert.Contains("НВО", t.Title);
            Assert.Equal(7, t.TargetGrade);
        });
    }
}
