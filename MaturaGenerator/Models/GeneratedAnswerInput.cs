using System.Text.Json.Serialization;

namespace MaturaGenerator.Models;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(Slider), "slider")]
[JsonDerivedType(typeof(MultipleChoice), "multichoice")]
public abstract record GeneratedAnswerInput
{
    private GeneratedAnswerInput() { }

    public sealed record Slider(int MinValue, int MaxValue) : GeneratedAnswerInput;

    public sealed record MultipleChoice(IReadOnlyList<decimal> Choices) : GeneratedAnswerInput;
}
