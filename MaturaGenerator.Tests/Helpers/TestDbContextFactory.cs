using MaturaGenerator.Data;
using Microsoft.EntityFrameworkCore;

namespace MaturaGenerator.Tests.Helpers;

public static class TestDbContextFactory
{
    public static MaturaDbContext Create()
    {
        var options = new DbContextOptionsBuilder<MaturaDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new MaturaDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
