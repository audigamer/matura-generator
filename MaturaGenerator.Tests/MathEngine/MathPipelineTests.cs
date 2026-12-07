using MaturaGenerator.MathEngine.Ast;
using MaturaGenerator.MathEngine.Parsing;
using MaturaGenerator.MathEngine.Rendering;
using MaturaGenerator.MathEngine.Transforms;
using MaturaGenerator.Models.Structs;

namespace MaturaGenerator.Tests.MathEngine;

public class MathPipelineTests
{
    [Fact]
    public void Parse_And_Render_SubstitutedSimplifiedExpression_WorksEndToEnd()
    {
        var ast = MathParser.Parse("@Ax^2 + @Bx + @C = 0");
        var substituted = ConstantSubstitutor.Substitute(ast, new Dictionary<string, object>
        {
            ["A"] = 1,
            ["B"] = -3,
            ["C"] = 0
        });
        var simplified = MathSimplifier.Simplify(substituted);
        var latex = LatexRenderer.Render(simplified);

        Assert.Equal("x^{2} - 3x = 0", latex);
    }

    [Theory]
    [InlineData("2 + 3 * 4", "2 + 3 \\cdot 4")]
    [InlineData("(2 + 3) * 4", "(2 + 3) \\cdot 4")]
    [InlineData("x <= 5", "x \\le 5")]
    [InlineData("x >= -2", "x \\ge -2")]
    [InlineData("x < 10", "x < 10")]
    [InlineData("x > 0", "x > 0")]
    public void Parse_And_Render_OperatorsAndInequalities(string expr, string expectedLatex)
    {
        var ast = MathParser.Parse(expr);
        var simplified = MathSimplifier.Simplify(ast);
        var latex = LatexRenderer.Render(simplified);

        Assert.Equal(expectedLatex, latex);
    }

    [Fact]
    public void ConstantSubstitutor_SubstitutesFractionAndLeavesUnassignedConstant()
    {
        var ast = MathParser.Parse("@A * x + @B");
        var result = ConstantSubstitutor.Substitute(ast, new Dictionary<string, object>
        {
            ["A"] = new Fraction(3, 4)
        });

        var latex = LatexRenderer.Render(result);
        Assert.Equal("\\frac{3}{4}x + B", latex);
    }

    [Theory]
    [InlineData("-(-x)", "x")]
    [InlineData("+(x)", "x")]
    [InlineData("a - (-b)", "a + b")]
    [InlineData("1 * x", "x")]
    [InlineData("-1 * x", "-x")]
    [InlineData("0 * x", "0")]
    public void MathSimplifier_SimplifiesCommonPatterns(string expr, string expectedLatex)
    {
        var ast = MathParser.Parse(expr);
        var simplified = MathSimplifier.Simplify(ast);
        Assert.Equal(expectedLatex, LatexRenderer.Render(simplified));
    }

    [Fact]
    public void MathParser_ThrowsOnMalformedExpression()
    {
        Assert.ThrowsAny<Exception>(() => MathParser.Parse("2 + * 3"));
        Assert.ThrowsAny<Exception>(() => MathParser.Parse("(2 + 3"));
    }

    [Fact]
    public void Fraction_ToString_FormatsIntegerAndFraction()
    {
        Assert.Equal("5", new Fraction(5, 1).ToString());
        Assert.Equal("3/4", new Fraction(3, 4).ToString());
        Assert.Equal("-2/5", new Fraction(-2, 5).ToString());
    }
}
