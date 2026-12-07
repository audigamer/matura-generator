using MaturaGenerator.Models;
using MaturaGenerator.Models.ViewModels;
using MaturaGenerator.Services;
using MaturaGenerator.Tests.Helpers;

namespace MaturaGenerator.Tests.Services;

public class ProblemTemplateServiceTests
{
    [Fact]
    public async Task Create_GetForEdit_Update_Delete_Lifecycle()
    {
        await using var context = TestDbContextFactory.Create();
        var group = new ProblemGroup { Name = "Алгебра", TargetGrade = 7 };
        context.ProblemGroups.Add(group);
        await context.SaveChangesAsync();

        var service = new ProblemTemplateService(context);

        var id = await service.CreateTemplateAsync(new ProblemTemplateViewModel
        {
            Title = "Квадратно уравнение",
            TargetGrade = 8,
            Statements = ["Решете [@Ax^2 + @B = 0]"],
            Domains =
            [
                new DomainInputModel { Type = "int", ConstantName = "@A", MinValue = 1, MaxValue = 5 }
            ],
            Rules = ["@A != 0"],
            AnswerRule = new AnswersInputModel
            {
                Type = "Slider",
                CorrectAnswerRule = "@A + 1",
                SliderBottomBound = -10,
                SliderUpperBound = 10
            },
            SelectedGroupIds = [group.Id]
        });

        var editVm = await service.GetTemplateForEditAsync(id);
        Assert.NotNull(editVm);
        Assert.Equal("Квадратно уравнение", editVm.Title);
        Assert.Equal(8, editVm.TargetGrade);
        Assert.Single(editVm.Domains);
        Assert.Single(editVm.Rules);
        Assert.Equal([group.Id], editVm.SelectedGroupIds);

        var updated = await service.UpdateTemplateAsync(id, new ProblemTemplateViewModel
        {
            Id = id,
            Title = "Линейно уравнение",
            TargetGrade = 7,
            Statements = ["Решете [@Ax = 4]"],
            Domains = [new DomainInputModel { Type = "int", ConstantName = "@A", MinValue = 1, MaxValue = 4 }],
            Rules = [],
            AnswerRule = new AnswersInputModel
            {
                Type = "MultiChoice",
                CorrectAnswerRule = "4 / @A",
                ChoiceRules = ["1", "2", "3"]
            },
            SelectedGroupIds = []
        });

        Assert.True(updated);
        var entity = await service.GetTemplateByIdAsync(id);
        Assert.NotNull(entity);
        Assert.Equal("Линейно уравнение", entity.Title);
        Assert.Equal(7, entity.TargetGrade);
        Assert.Empty(entity.Groups);

        Assert.True(await service.DeleteTemplateAsync(id));
        Assert.False(await service.DeleteTemplateAsync(id));
        Assert.Null(await service.GetTemplateByIdAsync(id));
    }

    [Fact]
    public async Task GetSampleTemplateIdAsync_ReturnsPreferredOrFallback()
    {
        await using var context = TestDbContextFactory.Create();
        var service = new ProblemTemplateService(context);

        Assert.Null(await service.GetSampleTemplateIdAsync(1));

        var t = new ProblemTemplate { Id = 10, Title = "Sample", TargetGrade = 7, Statements = ["[1]"] };
        context.ProblemTemplates.Add(t);
        await context.SaveChangesAsync();

        Assert.Equal(10, await service.GetSampleTemplateIdAsync(10));
        Assert.Equal(10, await service.GetSampleTemplateIdAsync(999));
    }

    [Fact]
    public async Task GetPagedTemplatesAsync_PaginatesAt20AndFilters()
    {
        await using var context = TestDbContextFactory.Create();
        for (int i = 1; i <= 23; i++)
        {
            context.ProblemTemplates.Add(new ProblemTemplate
            {
                Title = i <= 4 ? $"Матура задача {i}" : $"Друга задача {i}",
                TargetGrade = (i % 5) + 6,
                Statements = ["[1]"]
            });
        }
        await context.SaveChangesAsync();

        var service = new ProblemTemplateService(context);

        var page1 = await service.GetPagedTemplatesAsync(new ListFilterQuery { Page = 1 });
        var page2 = await service.GetPagedTemplatesAsync(new ListFilterQuery { Page = 2 });

        Assert.Equal(23, page1.TotalCount);
        Assert.Equal(2, page1.TotalPages);
        Assert.Equal(20, page1.Items.Count);
        Assert.Equal(3, page2.Items.Count);

        var filtered = await service.GetPagedTemplatesAsync(new ListFilterQuery
        {
            Search = "Матура",
            MinGrade = 7,
            MaxGrade = 9
        });

        Assert.All(filtered.Items, t =>
        {
            Assert.Contains("Матура", t.Title);
            Assert.InRange(t.TargetGrade, 7, 9);
        });
    }
}
