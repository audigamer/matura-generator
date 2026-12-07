using MaturaGenerator.Data;
using MaturaGenerator.Models;
using MaturaGenerator.Models.ViewModels;
using MaturaGenerator.Services;
using MaturaGenerator.Tests.Helpers;
using Moq;

namespace MaturaGenerator.Tests.Services;

public class TestServiceTests
{
    private static async Task<(TestTemplate template, ProblemTemplate problem)> SeedTestTemplateAsync(MaturaDbContext context)
    {
        var problem = new ProblemTemplate
        {
            Title = "Sample Problem",
            TargetGrade = 7,
            Statements = ["[1 + 1]"]
        };
        var group = new ProblemGroup
        {
            Name = "Group 1",
            TargetGrade = 7,
            Templates = [problem]
        };
        var testTemplate = new TestTemplate
        {
            Title = "Тест 7 клас",
            TargetGrade = 7,
            TimeLimitMinutes = 20,
            Slots = [new TestSlot { OrderIndex = 0, ProblemGroup = group }]
        };

        context.TestTemplates.Add(testTemplate);
        await context.SaveChangesAsync();
        return (testTemplate, problem);
    }

    private static Mock<IProblemGeneratorService> CreateGeneratorMock(ProblemTemplate problem, decimal expected = 2m)
    {
        var mock = new Mock<IProblemGeneratorService>();
        mock.Setup(g => g.Generate(It.IsAny<ProblemTemplate>())).Returns(new GeneratedProblem
        {
            Template = problem,
            RenderedText = "$1 + 1$",
            ExpectedAnswer = expected,
            AnswerInput = new GeneratedAnswerInput.Slider(0, 10)
        });
        return mock;
    }

    [Fact]
    public async Task StartTest_SaveDraft_CheckProblem_FinishTest_Workflow()
    {
        await using var context = TestDbContextFactory.Create();
        var (testTemplate, problem) = await SeedTestTemplateAsync(context);
        var generatorMock = CreateGeneratorMock(problem, expected: 2m);
        var testTemplateService = new TestTemplateService(context, new ProblemGroupService(context));
        var service = new TestService(context, testTemplateService, generatorMock.Object);

        const string userId = "user-1";
        var started = await service.StartTestAsync(testTemplate.Id, userId);

        Assert.NotNull(started);
        Assert.Single(started.Problems);

        // Wrong user cannot save draft
        Assert.False(await service.SaveDraftAsync(started.SessionId, "other-user", 0, 2m));
        // Valid user saves draft
        Assert.True(await service.SaveDraftAsync(started.SessionId, userId, 0, 2m));

        // Check problem with correct answer
        var check = await service.CheckProblemAsync(started.SessionId, userId, 0, 2m);
        Assert.True(check.Success);
        Assert.True(check.IsCorrect);
        Assert.Equal(1, check.Score);

        // Cannot re-check already answered problem
        var recheck = await service.CheckProblemAsync(started.SessionId, userId, 0, 99m);
        Assert.False(recheck.Success);

        // Finish test
        var finish = await service.FinishTestAsync(started.SessionId, userId, timeExpired: false);
        Assert.True(finish.Success);
        Assert.Equal(1, finish.Score);
        Assert.Equal(1, finish.TotalProblems);
        Assert.False(finish.TimeExpired);

        // Details visible to owner, hidden from other users
        Assert.Null(await service.GetSessionDetailsAsync(started.SessionId, "other-user"));
        var details = await service.GetSessionDetailsAsync(started.SessionId, userId);
        Assert.NotNull(details);
        Assert.Equal(TestSessionStatus.Completed, details.Status);
    }

    [Fact]
    public async Task FinishTest_GradesPendingDraftsAndMarksExpiredWhenTimeExpired()
    {
        await using var context = TestDbContextFactory.Create();
        var (testTemplate, problem) = await SeedTestTemplateAsync(context);
        var generatorMock = CreateGeneratorMock(problem, expected: 5m);
        var testTemplateService = new TestTemplateService(context, new ProblemGroupService(context));
        var service = new TestService(context, testTemplateService, generatorMock.Object);

        var started = await service.StartTestAsync(testTemplate.Id, "user-1");
        Assert.NotNull(started);

        var finish = await service.FinishTestAsync(
            started.SessionId,
            "user-1",
            timeExpired: true,
            pendingDrafts: new Dictionary<int, decimal> { [0] = 5m });

        Assert.True(finish.Success);
        Assert.True(finish.TimeExpired);
        Assert.Equal(1, finish.Score);
    }

    [Fact]
    public async Task GetPagedUserHistoryAsync_PaginatesAt20AndFiltersByUserTitleAndGrade()
    {
        await using var context = TestDbContextFactory.Create();
        var t7 = new TestTemplate { Title = "Алгебра тест", TargetGrade = 7, TimeLimitMinutes = 20 };
        var t12 = new TestTemplate { Title = "Матура тест", TargetGrade = 12, TimeLimitMinutes = 40 };
        context.TestTemplates.AddRange(t7, t12);
        await context.SaveChangesAsync();

        for (int i = 0; i < 22; i++)
        {
            context.TestSessions.Add(new TestSession
            {
                UserId = "user-1",
                TestTemplateId = i < 5 ? t7.Id : t12.Id,
                Status = TestSessionStatus.Completed,
                TotalQuestions = 10,
                Score = 8
            });
        }
        context.TestSessions.Add(new TestSession
        {
            UserId = "other-user",
            TestTemplateId = t7.Id,
            Status = TestSessionStatus.Completed
        });
        await context.SaveChangesAsync();

        var service = new TestService(
            context,
            new TestTemplateService(context, new ProblemGroupService(context)),
            new Mock<IProblemGeneratorService>().Object);

        var page1 = await service.GetPagedUserHistoryAsync("user-1", new ListFilterQuery { Page = 1 });
        var page2 = await service.GetPagedUserHistoryAsync("user-1", new ListFilterQuery { Page = 2 });

        Assert.Equal(22, page1.TotalCount);
        Assert.Equal(20, page1.Items.Count);
        Assert.Equal(2, page2.Items.Count);

        var filtered = await service.GetPagedUserHistoryAsync("user-1", new ListFilterQuery
        {
            Search = "Алгебра",
            MinGrade = 6,
            MaxGrade = 8
        });

        Assert.Equal(5, filtered.TotalCount);
        Assert.All(filtered.Items, item => Assert.Equal(7, item.TargetGrade));
    }
}
