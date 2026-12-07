using MaturaGenerator.Evaluation;
using MaturaGenerator.Models;
using MaturaGenerator.Models.AnswerRules;
using MaturaGenerator.Models.DomainConstraints;
using MaturaGenerator.Services;

namespace MaturaGenerator.Tests.Services;

public class ProblemGeneratorServiceTests
{
    private readonly ProblemGeneratorService _service = new(new NCalcRuleEvaluator());

    [Fact]
    public void Generate_SliderTemplate_ProducesRenderedLatexAndExpectedAnswer()
    {
        var template = new ProblemTemplate
        {
            Id = 1,
            Title = "Linear equation",
            TargetGrade = 7,
            Statements = ["Решете [@Ax + @B = @C]"],
            Domains =
            [
                new IntDomain { ConstantNames = "A", MinValue = 2, MaxValue = 2 },
                new IntDomain { ConstantNames = "B", MinValue = 3, MaxValue = 3 },
                new IntDomain { ConstantNames = "C", MinValue = 11, MaxValue = 11 }
            ],
            Rules = [new TemplateRule { Expression = "A != 0" }],
            AnswerRule = new CustomAnswerRule
            {
                CorrectAnswerRule = "(C - B) / A",
                SliderBottomBound = -10,
                SliderUpperBound = 10
            }
        };

        var result = _service.Generate(template);

        Assert.Contains("$2x + 3 = 11$", result.RenderedText);
        Assert.Equal(4m, result.ExpectedAnswer);
        var slider = Assert.IsType<GeneratedAnswerInput.Slider>(result.AnswerInput);
        Assert.Equal(-10, slider.MinValue);
        Assert.Equal(10, slider.MaxValue);
    }

    [Fact]
    public void Generate_MultiChoiceTemplate_IncludesCorrectAndDistractorChoices()
    {
        var template = new ProblemTemplate
        {
            Id = 2,
            Title = "Sum",
            TargetGrade = 5,
            Statements = ["Колко е [@A + @B]?"],
            Domains =
            [
                new IntDomain { ConstantNames = "A", MinValue = 3, MaxValue = 3 },
                new IntDomain { ConstantNames = "B", MinValue = 4, MaxValue = 4 }
            ],
            AnswerRule = new MultiChoiceAnswerRule
            {
                CorrectAnswerRule = "A + B",
                ChoiceRules = ["A + B + 1", "A + B - 1", "A * B"]
            }
        };

        var result = _service.Generate(template);

        Assert.Equal(7m, result.ExpectedAnswer);
        var mc = Assert.IsType<GeneratedAnswerInput.MultipleChoice>(result.AnswerInput);
        Assert.Equal(4, mc.Choices.Count);
        Assert.Contains(7m, mc.Choices);
        Assert.Contains(8m, mc.Choices);
        Assert.Contains(6m, mc.Choices);
        Assert.Contains(12m, mc.Choices);
    }

    [Fact]
    public void Generate_FractionDomain_SubstitutesAndEvaluates()
    {
        var template = new ProblemTemplate
        {
            Id = 3,
            Title = "Fraction",
            TargetGrade = 6,
            Statements = ["Стойността на [@F] е:"],
            Domains =
            [
                new FractionDomain
                {
                    ConstantNames = "F",
                    MinNumerator = 1,
                    MaxNumerator = 1,
                    MinDenominator = 2,
                    MaxDenominator = 2
                }
            ],
            AnswerRule = new CustomAnswerRule
            {
                CorrectAnswerRule = "F",
                SliderBottomBound = 0,
                SliderUpperBound = 5
            }
        };

        var result = _service.Generate(template);

        Assert.Equal(0.5m, result.ExpectedAnswer);
        Assert.Contains("\\frac{1}{2}", result.RenderedText);
    }

    [Fact]
    public void Generate_ThrowsProblemGenerationException_WhenInvariantCannotBeSatisfied()
    {
        var template = new ProblemTemplate
        {
            Id = 4,
            Title = "Impossible",
            Statements = ["[@A]"],
            Domains = [new IntDomain { ConstantNames = "A", MinValue = 1, MaxValue = 1 }],
            Rules = [new TemplateRule { Expression = "A > 100" }],
            AnswerRule = new CustomAnswerRule { CorrectAnswerRule = "A", SliderBottomBound = 0, SliderUpperBound = 10 }
        };

        Assert.Throws<ProblemGenerationException>(() => _service.Generate(template));
    }

    [Fact]
    public void Generate_ThrowsProblemGenerationException_WhenAnswerRuleMissing()
    {
        var noAnswerRule = new ProblemTemplate
        {
            Title = "No answer rule",
            Statements = ["[1 + 1]"],
            AnswerRule = null
        };

        Assert.Throws<ProblemGenerationException>(() => _service.Generate(noAnswerRule));
    }
}
