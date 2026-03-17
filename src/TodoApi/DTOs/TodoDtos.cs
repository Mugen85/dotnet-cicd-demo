namespace TodoApi.DTOs;

public sealed record CreateTodoDto(
    string Title,
    string? Description
);

public sealed record UpdateTodoDto(
    string? Title,
    string? Description,
    bool? IsCompleted
);

public sealed record TodoItemDto(
    int Id,
    string Title,
    string? Description,
    bool IsCompleted,
    DateTime CreatedAt,
    DateTime? CompletedAt
);
