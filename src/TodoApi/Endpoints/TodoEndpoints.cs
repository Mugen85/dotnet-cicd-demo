using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models;

namespace TodoApi.Endpoints;

public static class TodoEndpoints
{
    public static IEndpointRouteBuilder MapTodoEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/todos")
               .WithTags("Todos");

        group.MapGet("/", GetAllTodos)
             .WithName("GetAllTodos")
             .WithSummary("Retrieves all todo items");

        group.MapGet("/{id:int}", GetTodoById)
             .WithName("GetTodoById")
             .WithSummary("Retrieves a specific todo item by ID");

        group.MapPost("/", CreateTodo)
             .WithName("CreateTodo")
             .WithSummary("Creates a new todo item");

        group.MapPut("/{id:int}", UpdateTodo)
             .WithName("UpdateTodo")
             .WithSummary("Updates an existing todo item");

        group.MapDelete("/{id:int}", DeleteTodo)
             .WithName("DeleteTodo")
             .WithSummary("Deletes a todo item");

        return app;
    }

    // --- Handlers ---

    private static async Task<IResult> GetAllTodos(ITodoRepository repo, CancellationToken ct)
    {
        var items = await repo.GetAllAsync(ct);
        var dtos = items.Select(ToDto);
        return Results.Ok(dtos);
    }

    private static async Task<IResult> GetTodoById(int id, ITodoRepository repo, CancellationToken ct)
    {
        var item = await repo.GetByIdAsync(id, ct);
        return item is null
            ? Results.NotFound(new { Message = $"Todo with id {id} not found." })
            : Results.Ok(ToDto(item));
    }

    private static async Task<IResult> CreateTodo(CreateTodoDto dto, ITodoRepository repo, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
            return Results.BadRequest(new { Message = "Title is required." });

        var item = new TodoItem
        {
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim()
        };

        var created = await repo.CreateAsync(item, ct);
        return Results.CreatedAtRoute("GetTodoById", new { id = created.Id }, ToDto(created));
    }

    private static async Task<IResult> UpdateTodo(int id, UpdateTodoDto dto, ITodoRepository repo, CancellationToken ct)
    {
        var updated = await repo.UpdateAsync(id, item =>
        {
            if (dto.Title is not null) item.Title = dto.Title.Trim();
            if (dto.Description is not null) item.Description = dto.Description.Trim();
            if (dto.IsCompleted is not null)
            {
                item.IsCompleted = dto.IsCompleted.Value;
                item.CompletedAt = dto.IsCompleted.Value ? DateTime.UtcNow : null;
            }
        }, ct);

        return updated is null
            ? Results.NotFound(new { Message = $"Todo with id {id} not found." })
            : Results.Ok(ToDto(updated));
    }

    private static async Task<IResult> DeleteTodo(int id, ITodoRepository repo, CancellationToken ct)
    {
        var deleted = await repo.DeleteAsync(id, ct);
        return deleted ? Results.NoContent() : Results.NotFound();
    }

    // --- Mapping ---

    private static TodoItemDto ToDto(TodoItem item) => new(
        item.Id,
        item.Title,
        item.Description,
        item.IsCompleted,
        item.CreatedAt,
        item.CompletedAt
    );
}
