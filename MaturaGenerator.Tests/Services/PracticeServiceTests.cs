using MaturaGenerator.Models;
using MaturaGenerator.Models.ViewModels;
using MaturaGenerator.Services;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace MaturaGenerator.Tests.Services;

public class PracticeServiceTests
{
    private static GeneratedProblem CreateSampleProblem(decimal expected = 5m) => new()
    {
        Template = new ProblemTemplate { Id = 1, Title = "Test" },
        RenderedText = "Sample",
        ExpectedAnswer = expected,
        AnswerInput = new GeneratedAnswerInput.Slider(0, 10)
    };

    [Fact]
    public void StartPracticeSession_ReturnsActive_WhenGenerationSucceeds()
    {
        var generatorMock = new Mock<IProblemGeneratorService>();
        var template = new ProblemTemplate { Id = 1, Title = "Test" };
        generatorMock.Setup(g => g.Generate(template)).Returns(CreateSampleProblem(42m));

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new PracticeService(generatorMock.Object, cache);

        var result = service.StartPracticeSession(template);

        var active = Assert.IsType<PracticeSessionViewModel.Active>(result);
        Assert.Equal(42m, active.Problem.ExpectedAnswer);
        Assert.True(cache.TryGetValue(active.SessionId, out _));
    }

    [Fact]
    public void StartPracticeSession_ReturnsError_WhenGenerationThrows()
    {
        var generatorMock = new Mock<IProblemGeneratorService>();
        var template = new ProblemTemplate { Id = 1, Title = "Broken" };
        generatorMock
            .Setup(g => g.Generate(template))
            .Throws(new ProblemGenerationException(ProblemGenerationError.InvalidAnswerRuleSyntax));

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new PracticeService(generatorMock.Object, cache);

        var result = service.StartPracticeSession(template);

        var error = Assert.IsType<PracticeSessionViewModel.Error>(result);
        Assert.Equal(ProblemGenerationError.InvalidAnswerRuleSyntax, error.Details);
    }

    [Fact]
    public void CheckAnswer_ReturnsCorrect_ThenRemovesSession()
    {
        var generatorMock = new Mock<IProblemGeneratorService>();
        var template = new ProblemTemplate { Id = 1, Title = "Test" };
        generatorMock.Setup(g => g.Generate(template)).Returns(CreateSampleProblem(5m));

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new PracticeService(generatorMock.Object, cache);

        var active = Assert.IsType<PracticeSessionViewModel.Active>(service.StartPracticeSession(template));

        var check = service.CheckAnswer(active.SessionId, 5.005m);
        Assert.IsType<AnswerCheckResult.Correct>(check);

        // Session should be removed after checking
        var secondCheck = service.CheckAnswer(active.SessionId, 5m);
        Assert.IsType<AnswerCheckResult.SessionNotFound>(secondCheck);
    }

    [Fact]
    public void CheckAnswer_ReturnsIncorrect_WhenAnswerDoesNotMatch()
    {
        var generatorMock = new Mock<IProblemGeneratorService>();
        var template = new ProblemTemplate { Id = 1, Title = "Test" };
        generatorMock.Setup(g => g.Generate(template)).Returns(CreateSampleProblem(10m));

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new PracticeService(generatorMock.Object, cache);

        var active = Assert.IsType<PracticeSessionViewModel.Active>(service.StartPracticeSession(template));
        var check = service.CheckAnswer(active.SessionId, 3m);

        var incorrect = Assert.IsType<AnswerCheckResult.Incorrect>(check);
        Assert.Equal(10m, incorrect.CorrectAnswer);
    }

    [Fact]
    public void CheckAnswer_ReturnsTimeExpired_WhenDeadlinePassed()
    {
        var generatorMock = new Mock<IProblemGeneratorService>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var sessionId = Guid.NewGuid();

        cache.Set(sessionId, new PracticeProblemState
        {
            SessionId = sessionId,
            TemplateId = 1,
            CorrectAnswer = 5m,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            TimeLimit = TimeSpan.FromSeconds(120)
        });

        var service = new PracticeService(generatorMock.Object, cache);
        var check = service.CheckAnswer(sessionId, 5m);

        Assert.IsType<AnswerCheckResult.TimeExpired>(check);
    }
}
