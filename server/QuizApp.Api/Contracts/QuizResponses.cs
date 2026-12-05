namespace QuizApp.Api.Contracts;

/// <summary>One quiz in the catalogue list.</summary>
public sealed record QuizSummaryResponse(int Id, string Title, int QuestionCount);

/// <summary>A quiz with its questions and options. Never carries the answer key.</summary>
public sealed record QuizDetailResponse(
    int Id,
    string Title,
    string? Description,
    IReadOnlyList<QuestionResponse> Questions);

/// <summary>A question without its explanation — the explanation states the answer.</summary>
public sealed record QuestionResponse(
    int Id,
    string Text,
    int Position,
    IReadOnlyList<OptionResponse> Options);

/// <summary>An answer choice without the correctness flag.</summary>
public sealed record OptionResponse(int Id, string Text, int Position);
