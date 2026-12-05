using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using QuizApp.Api.Contracts;
using QuizApp.Api.Data;
using QuizApp.Api.Data.Entities;

namespace QuizApp.Api.Endpoints;

/// <summary>
/// The quiz catalogue. Every response here is key-free: the answer key lives on the entity and
/// only the scoring path reads it (see `AGENTS.md` R1/R2).
/// </summary>
public static class QuizEndpoints
{
    public static void MapQuizEndpoints(this WebApplication app)
    {
        app.MapGet("/api/quizzes", ListQuizzesAsync)
            .WithTags("Quizzes")
            .WithName("ListQuizzes")
            .WithOpenApi();

        app.MapGet("/api/quizzes/{id:int}", GetQuizAsync)
            .WithTags("Quizzes")
            .WithName("GetQuiz")
            .WithOpenApi();
    }

    private static async Task<Ok<List<QuizSummaryResponse>>> ListQuizzesAsync(AppDbContext db)
    {
        var quizzes = await db.Quizzes
            .OrderBy(quiz => quiz.Title)
            .Select(quiz => new QuizSummaryResponse(quiz.Id, quiz.Title, quiz.Questions.Count))
            .ToListAsync();

        return TypedResults.Ok(quizzes);
    }

    private static async Task<Results<Ok<QuizDetailResponse>, NotFound>> GetQuizAsync(int id, AppDbContext db)
    {
        var quiz = await db.Quizzes
            .Include(item => item.Questions)
            .ThenInclude(question => question.Options)
            .FirstOrDefaultAsync(item => item.Id == id);

        return quiz is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(ToDetailResponse(quiz));
    }

    private static QuizDetailResponse ToDetailResponse(Quiz quiz) => new(
        quiz.Id,
        quiz.Title,
        quiz.Description,
        quiz.Questions
            .OrderBy(question => question.Position)
            .Select(question => new QuestionResponse(
                question.Id,
                question.Text,
                question.Position,
                question.Options
                    .OrderBy(option => option.Position)
                    .Select(option => new OptionResponse(option.Id, option.Text, option.Position))
                    .ToList()))
            .ToList());
}
