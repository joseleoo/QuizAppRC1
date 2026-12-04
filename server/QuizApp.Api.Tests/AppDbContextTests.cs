using Microsoft.EntityFrameworkCore;
using QuizApp.Api.Data;

namespace QuizApp.Api.Tests;

public class AppDbContextTests
{
    [Fact]
    public void Can_be_created_with_the_inmemory_provider()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: "QuizAppTests")
            .Options;

        using var context = new AppDbContext(options);

        Assert.NotNull(context.Database);
    }
}
