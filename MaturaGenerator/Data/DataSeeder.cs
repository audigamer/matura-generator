using MaturaGenerator.Models;
using Microsoft.EntityFrameworkCore;

namespace MaturaGenerator.Data;

public static class DataSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MaturaDbContext>();

        if (!await context.ProblemGroups.AnyAsync())
        {
            var templatesById = await context.ProblemTemplates
                .Where(t => new[] { 2, 3, 4, 5, 6, 7 }.Contains(t.Id))
                .ToDictionaryAsync(t => t.Id);

            var linearGroup = new ProblemGroup
            {
                Name = "Линейно уравнение",
                TargetGrade = 7
            };
            foreach (var id in new[] { 2, 3, 6 })
            {
                if (templatesById.TryGetValue(id, out var template))
                {
                    linearGroup.Templates.Add(template);
                }
            }

            var fractionsGroup = new ProblemGroup
            {
                Name = "Действия с дроби",
                TargetGrade = 7
            };
            foreach (var id in new[] { 4, 5, 7 })
            {
                if (templatesById.TryGetValue(id, out var template))
                {
                    fractionsGroup.Templates.Add(template);
                }
            }

            context.ProblemGroups.AddRange(linearGroup, fractionsGroup);
            await context.SaveChangesAsync();
        }

        if (!await context.TestTemplates.AnyAsync())
        {
            var linearGroup = await context.ProblemGroups
                .FirstOrDefaultAsync(g => g.Name == "Линейно уравнение");
            var fractionsGroup = await context.ProblemGroups
                .FirstOrDefaultAsync(g => g.Name == "Действия с дроби");

            if (linearGroup != null && fractionsGroup != null)
            {
                var testTemplate = new TestTemplate
                {
                    Title = "Дроби и уравнения",
                    TargetGrade = 5,
                    TimeLimitMinutes = 5,
                    Slots =
                    [
                        new TestSlot { OrderIndex = 0, ProblemGroupId = fractionsGroup.Id },
                        new TestSlot { OrderIndex = 1, ProblemGroupId = fractionsGroup.Id },
                        new TestSlot { OrderIndex = 2, ProblemGroupId = linearGroup.Id },
                        new TestSlot { OrderIndex = 3, ProblemGroupId = linearGroup.Id }
                    ]
                };

                context.TestTemplates.Add(testTemplate);
                await context.SaveChangesAsync();
            }
        }
    }
}
