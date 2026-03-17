using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Models;
using Xunit; 

namespace TodoApi.Tests;

/// <summary>
/// Unit test per TodoRepository.
/// Usa InMemory database: ogni test riceve un db pulito e isolato.
/// </summary>
public sealed class TodoRepositoryTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly TodoRepository _sut; // System Under Test

    public TodoRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Guid unico = db isolato per test
            .Options;

        _db = new AppDbContext(options);
        _sut = new TodoRepository(_db);
    }

    // --- GetAllAsync ---

    [Fact]
    public async Task GetAllAsync_WhenEmpty_ReturnsEmptyList()
    {
        var result = await _sut.GetAllAsync();

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllAsync_WithItems_ReturnsAllItems()
    {
        await SeedAsync("First", "Second", "Third");

        var result = await _sut.GetAllAsync();

        result.Should().HaveCount(3);
    }

    // --- GetByIdAsync ---

    [Fact]
    public async Task GetByIdAsync_WithValidId_ReturnsTodoItem()
    {
        var seeded = await SeedSingleAsync("Test Todo");

        var result = await _sut.GetByIdAsync(seeded.Id);

        result.Should().NotBeNull();
        result!.Title.Should().Be("Test Todo");
    }

    [Fact]
    public async Task GetByIdAsync_WithInvalidId_ReturnsNull()
    {
        var result = await _sut.GetByIdAsync(999);

        result.Should().BeNull();
    }

    // --- CreateAsync ---

    [Fact]
    public async Task CreateAsync_WithValidItem_AssignsId()
    {
        var item = new TodoItem { Title = "New Item" };

        var created = await _sut.CreateAsync(item);

        created.Id.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task CreateAsync_WithValidItem_PersistsToDatabase()
    {
        var item = new TodoItem { Title = "Persisted Item" };

        await _sut.CreateAsync(item);

        var fromDb = await _db.Todos.FindAsync(item.Id);
        fromDb.Should().NotBeNull();
        fromDb!.Title.Should().Be("Persisted Item");
    }

    // --- UpdateAsync ---

    [Fact]
    public async Task UpdateAsync_WithValidId_UpdatesItem()
    {
        var seeded = await SeedSingleAsync("Original Title");

        var updated = await _sut.UpdateAsync(seeded.Id, item => item.Title = "Updated Title");

        updated.Should().NotBeNull();
        updated!.Title.Should().Be("Updated Title");
    }

    [Fact]
    public async Task UpdateAsync_WithInvalidId_ReturnsNull()
    {
        var result = await _sut.UpdateAsync(999, _ => { });

        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_WhenCompleted_SetsCompletedAt()
    {
        var seeded = await SeedSingleAsync("Completable");

        var updated = await _sut.UpdateAsync(seeded.Id, item =>
        {
            item.IsCompleted = true;
            item.CompletedAt = DateTime.UtcNow;
        });

        updated!.IsCompleted.Should().BeTrue();
        updated.CompletedAt.Should().NotBeNull();
    }

    // --- DeleteAsync ---

    [Fact]
    public async Task DeleteAsync_WithValidId_ReturnsTrue()
    {
        var seeded = await SeedSingleAsync("To Delete");

        var result = await _sut.DeleteAsync(seeded.Id);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_WithValidId_RemovesFromDatabase()
    {
        var seeded = await SeedSingleAsync("To Delete");

        await _sut.DeleteAsync(seeded.Id);

        var fromDb = await _db.Todos.FindAsync(seeded.Id);
        fromDb.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_WithInvalidId_ReturnsFalse()
    {
        var result = await _sut.DeleteAsync(999);

        result.Should().BeFalse();
    }

    // --- Helpers ---

    private async Task<TodoItem> SeedSingleAsync(string title)
    {
        var item = new TodoItem { Title = title };
        _db.Todos.Add(item);
        await _db.SaveChangesAsync();
        return item;
    }

    private async Task SeedAsync(params string[] titles)
    {
        foreach (var title in titles)
            _db.Todos.Add(new TodoItem { Title = title });
        await _db.SaveChangesAsync();
    }

    public void Dispose() => _db.Dispose();
}
