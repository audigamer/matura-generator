using MaturaGenerator.Data;
using MaturaGenerator.Hubs;
using MaturaGenerator.Models;
using MaturaGenerator.Services;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace MaturaGenerator.Tests.Services;

public class MatchServiceTests
{
    private static ServiceProvider BuildServiceProvider(string dbName, decimal expectedAnswer = 7m)
    {
        var services = new ServiceCollection();
        services.AddDbContext<MaturaDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddScoped<IProblemGroupService, ProblemGroupService>();
        services.AddScoped<ITestTemplateService, TestTemplateService>();

        var genMock = new Mock<IProblemGeneratorService>();
        genMock.Setup(g => g.Generate(It.IsAny<ProblemTemplate>())).Returns((ProblemTemplate t) => new GeneratedProblem
        {
            Template = t,
            RenderedText = "$3 + 4$",
            ExpectedAnswer = expectedAnswer,
            AnswerInput = new GeneratedAnswerInput.Slider(0, 20)
        });
        services.AddScoped<IProblemGeneratorService>(_ => genMock.Object);

        return services.BuildServiceProvider();
    }

    private static Mock<IHubContext<MatchHub>> CreateHubContextMock()
    {
        var clientsMock = new Mock<IHubClients>();
        var clientProxyMock = new Mock<ISingleClientProxy>();
        clientsMock.Setup(c => c.Client(It.IsAny<string>())).Returns(clientProxyMock.Object);
        clientsMock.Setup(c => c.Group(It.IsAny<string>())).Returns(clientProxyMock.Object);
        clientsMock.Setup(c => c.User(It.IsAny<string>())).Returns(clientProxyMock.Object);

        var hubMock = new Mock<IHubContext<MatchHub>>();
        hubMock.Setup(h => h.Clients).Returns(clientsMock.Object);
        return hubMock;
    }

    [Fact]
    public async Task JoinQueue_PairsTwoPlayers_AndSupportsArenaDraftCheckAndFinish()
    {
        var dbName = Guid.NewGuid().ToString();
        using var sp = BuildServiceProvider(dbName, expectedAnswer: 7m);

        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MaturaDbContext>();
            var problem = new ProblemTemplate { Title = "P1", TargetGrade = 7, Statements = ["[3 + 4]"] };
            var group = new ProblemGroup { Name = "G1", TargetGrade = 7, Templates = [problem] };
            var test = new TestTemplate
            {
                Title = "Duel Test",
                TargetGrade = 7,
                TimeLimitMinutes = 5,
                Slots = [new TestSlot { OrderIndex = 0, ProblemGroup = group }]
            };
            db.TestTemplates.Add(test);
            await db.SaveChangesAsync();
        }

        var hubMock = CreateHubContextMock();
        var scopeFactory = sp.GetRequiredService<IServiceScopeFactory>();
        var matchService = new MatchService(scopeFactory, hubMock.Object);

        await matchService.JoinQueueAsync("u1", "Alice", "conn-1");
        await matchService.JoinQueueAsync("u2", "Bob", "conn-2");

        Guid matchId;
        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MaturaDbContext>();
            var match = await db.Matches.FirstOrDefaultAsync();
            Assert.NotNull(match);
            Assert.Equal("u1", match.Player1Id);
            Assert.Equal("u2", match.Player2Id);
            matchId = match.Id;
        }

        // Non-participant cannot enter arena
        Assert.Null(await matchService.GetArenaAsync(matchId, "intruder"));

        var arena = await matchService.GetArenaAsync(matchId, "u1");
        Assert.NotNull(arena);
        Assert.Single(arena.Problems);

        // Save draft, check problem, finish
        Assert.True(await matchService.SaveDraftAsync(matchId, "u1", 0, 7m));
        var check = await matchService.CheckProblemAsync(matchId, "u1", 0, 7m);
        Assert.True(check.Success);
        Assert.True(check.IsCorrect);

        var finish1 = await matchService.FinishPlayerAsync(matchId, "u1", timeExpired: false);
        Assert.True(finish1.Success);

        var finish2 = await matchService.FinishPlayerAsync(matchId, "u2", timeExpired: false);
        Assert.True(finish2.Success);
    }
}
