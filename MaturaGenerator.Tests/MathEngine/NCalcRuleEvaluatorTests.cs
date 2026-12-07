using MaturaGenerator.Evaluation;
using MaturaGenerator.Models.Structs;

namespace MaturaGenerator.Tests.MathEngine;

public class NCalcRuleEvaluatorTests
{
    private readonly NCalcRuleEvaluator _evaluator = new();

    [Fact]
    public void SatisfiesAll_ReturnsTrue_WhenAllRulesHold()
    {
        var assignments = new Dictionary<string, object>
        {
            ["A"] = 4,
            ["B"] = 2,
            ["C"] = new Fraction(3, 1)
        };

        var rules = new[] { "A != 0", "A > B", "isinteger(C)", "   " };
        Assert.True(_evaluator.SatisfiesAll(rules, assignments));
    }

    [Fact]
    public void SatisfiesAll_ReturnsFalse_WhenAnyRuleFails()
    {
        var assignments = new Dictionary<string, object>
        {
            ["A"] = 0,
            ["B"] = new Fraction(1, 2)
        };

        Assert.False(_evaluator.SatisfiesAll(new[] { "A != 0" }, assignments));
        Assert.False(_evaluator.SatisfiesAll(new[] { "isinteger(B)" }, assignments));
    }

    [Fact]
    public void EvaluateRule_ReturnsFalse_OnInvalidExpression()
    {
        var result = _evaluator.EvaluateRule("invalid(((", new Dictionary<string, object>());
        Assert.False(result);
    }

    [Fact]
    public void Evaluate_ComputesExpressionAndHandlesEmpty()
    {
        var assignments = new Dictionary<string, object>
        {
            ["A"] = 3,
            ["B"] = 4
        };

        Assert.Null(_evaluator.Evaluate("  ", assignments));
        Assert.Equal(11m, Convert.ToDecimal(_evaluator.Evaluate("A * 2 + B + 1", assignments)));
    }

    [Fact]
    public void ValidateRule_ReturnsNullForValidAndErrorForInvalid()
    {
        Assert.Null(_evaluator.ValidateRule(""));
        Assert.Null(_evaluator.ValidateRule("A + B > 0"));
        Assert.NotNull(_evaluator.ValidateRule("A + * B"));
    }
}
