using MaturaGenerator.Models;
using MaturaGenerator.Models.ViewModels;
using MaturaGenerator.Services;
using MaturaGenerator.Tests.Helpers;

namespace MaturaGenerator.Tests.Services;

public class ProblemGroupServiceTests
{
    [Fact]
    public async Task Create_GetForEdit_Update_Delete_Lifecycle()
    {
        await using var context = TestDbContextFactory.Create();
        var t1 = new ProblemTemplate { Title = "T1", TargetGrade = 7, Statements = ["[1]"] };
        var t2 = new ProblemTemplate { Title = "T2", TargetGrade = 7, Statements = ["[2]"] };
        context.ProblemTemplates.AddRange(t1, t2);
        await context.SaveChangesAsync();

        var service = new ProblemGroupService(context);

        var id = await service.CreateGroupAsync(new ProblemGroupViewModel
        {
            Name = "Алгебра",
            Description = "Уравнения",
            TargetGrade = 7,
            SelectedTemplateIds = [t1.Id]
        });

        var editModel = await service.GetGroupForEditAsync(id);
        Assert.NotNull(editModel);
        Assert.Equal("Алгебра", editModel.Name);
        Assert.Equal([t1.Id], editModel.SelectedTemplateIds);

        var updated = await service.UpdateGroupAsync(id, new ProblemGroupViewModel
        {
            Id = id,
            Name = "Алгебра 2",
            TargetGrade = 8,
            SelectedTemplateIds = [t2.Id]
        });
        Assert.True(updated);

        var reloaded = await service.GetGroupByIdAsync(id);
        Assert.NotNull(reloaded);
        Assert.Equal("Алгебра 2", reloaded.Name);
        Assert.Equal(8, reloaded.TargetGrade);
        Assert.Single(reloaded.Templates);
        Assert.Equal(t2.Id, reloaded.Templates.First().Id);

        Assert.True(await service.DeleteGroupAsync(id));
        Assert.False(await service.DeleteGroupAsync(id));
        Assert.Null(await service.GetGroupByIdAsync(id));
    }

    [Fact]
    public async Task PickRandomTemplateAsync_ReturnsNullWhenEmpty_AndTemplateWhenPopulated()
    {
        await using var context = TestDbContextFactory.Create();
        var emptyGroup = new ProblemGroup { Name = "Empty", TargetGrade = 7 };
        var template = new ProblemTemplate { Title = "T1", TargetGrade = 7, Statements = ["[1]"] };
        var fullGroup = new ProblemGroup { Name = "Full", TargetGrade = 7, Templates = [template] };
        context.ProblemGroups.AddRange(emptyGroup, fullGroup);
        await context.SaveChangesAsync();

        var service = new ProblemGroupService(context);

        Assert.Null(await service.PickRandomTemplateAsync(9999));
        Assert.Null(await service.PickRandomTemplateAsync(emptyGroup.Id));
        var picked = await service.PickRandomTemplateAsync(fullGroup.Id);
        Assert.NotNull(picked);
        Assert.Equal(template.Id, picked.Id);
    }

    [Fact]
    public async Task GetPagedGroupsAsync_PaginatesAt20AndFiltersByNameAndGrade()
    {
        await using var context = TestDbContextFactory.Create();
        for (int i = 1; i <= 25; i++)
        {
            context.ProblemGroups.Add(new ProblemGroup
            {
                Name = i <= 5 ? $"Алгебра {i}" : $"Геометрия {i}",
                TargetGrade = (i % 6) + 5 // grades 5..10
            });
        }
        await context.SaveChangesAsync();

        var service = new ProblemGroupService(context);

        var page1 = await service.GetPagedGroupsAsync(new ListFilterQuery { Page = 1 });
        var page2 = await service.GetPagedGroupsAsync(new ListFilterQuery { Page = 2 });

        Assert.Equal(25, page1.TotalCount);
        Assert.Equal(2, page1.TotalPages);
        Assert.Equal(20, page1.Items.Count);
        Assert.Equal(5, page2.Items.Count);

        var filtered = await service.GetPagedGroupsAsync(new ListFilterQuery
        {
            Search = "Алгебра",
            MinGrade = 6,
            MaxGrade = 8
        });

        Assert.All(filtered.Items, g =>
        {
            Assert.Contains("Алгебра", g.Name);
            Assert.InRange(g.TargetGrade, 6, 8);
        });
    }
}
