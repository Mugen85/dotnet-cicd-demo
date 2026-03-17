using Microsoft.EntityFrameworkCore;
using TodoApi.Models;

namespace TodoApi.Data;

public interface ITodoRepository
{
    Task<IReadOnlyList<TodoItem>> GetAllAsync(CancellationToken ct = default);
    Task<TodoItem?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<TodoItem> CreateAsync(TodoItem item, CancellationToken ct = default);
    Task<TodoItem?> UpdateAsync(int id, Action<TodoItem> updateAction, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}

public sealed class TodoRepository(AppDbContext db) : ITodoRepository
{
    public async Task<IReadOnlyList<TodoItem>> GetAllAsync(CancellationToken ct = default)
        => await db.Todos.AsNoTracking().ToListAsync(ct);

    public async Task<TodoItem?> GetByIdAsync(int id, CancellationToken ct = default)
        => await db.Todos.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<TodoItem> CreateAsync(TodoItem item, CancellationToken ct = default)
    {
        db.Todos.Add(item);
        await db.SaveChangesAsync(ct);
        return item;
    }

    public async Task<TodoItem?> UpdateAsync(int id, Action<TodoItem> updateAction, CancellationToken ct = default)
    {
        var item = await db.Todos.FindAsync([id], ct);
        if (item is null) return null;

        updateAction(item);
        await db.SaveChangesAsync(ct);
        return item;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var item = await db.Todos.FindAsync([id], ct);
        if (item is null) return false;

        db.Todos.Remove(item);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
