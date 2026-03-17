using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using TodoApi.DTOs;
using Xunit; 

namespace TodoApi.Tests;

/// <summary>
/// Integration test per gli endpoint HTTP.
/// WebApplicationFactory avvia l'intera pipeline ASP.NET (middleware, DI, routing)
/// senza aprire una vera porta TCP — ideale per la CI.
/// </summary>
public sealed class TodoEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public TodoEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    // --- GET /api/todos ---

    [Fact]
    public async Task GetAll_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/todos");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetAll_ReturnsJsonArray()
    {
        var result = await _client.GetFromJsonAsync<List<TodoItemDto>>("/api/todos");

        result.Should().NotBeNull();
    }

    // --- POST /api/todos ---

    [Fact]
    public async Task Create_WithValidDto_Returns201Created()
    {
        var dto = new CreateTodoDto("Integration Test Todo", "Created via HTTP test");

        var response = await _client.PostAsJsonAsync("/api/todos", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Create_WithValidDto_ReturnsCreatedItem()
    {
        var dto = new CreateTodoDto("New Todo", "Description here");

        var response = await _client.PostAsJsonAsync("/api/todos", dto);
        var created = await response.Content.ReadFromJsonAsync<TodoItemDto>();

        created.Should().NotBeNull();
        created!.Id.Should().BeGreaterThan(0);
        created.Title.Should().Be("New Todo");
        created.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Create_WithEmptyTitle_Returns400BadRequest()
    {
        var dto = new CreateTodoDto("", null);

        var response = await _client.PostAsJsonAsync("/api/todos", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // --- GET /api/todos/{id} ---

    [Fact]
    public async Task GetById_WithExistingItem_ReturnsOk()
    {
        var created = await CreateTodoAsync("Find Me");

        var response = await _client.GetAsync($"/api/todos/{created.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetById_WithNonExistingId_Returns404()
    {
        var response = await _client.GetAsync("/api/todos/99999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // --- PUT /api/todos/{id} ---

    [Fact]
    public async Task Update_WithValidData_Returns200Ok()
    {
        var created = await CreateTodoAsync("To Update");
        var dto = new UpdateTodoDto("Updated Title", null, null);

        var response = await _client.PutAsJsonAsync($"/api/todos/{created.Id}", dto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Update_MarkingAsComplete_SetsCompletedAt()
    {
        var created = await CreateTodoAsync("To Complete");
        var dto = new UpdateTodoDto(null, null, IsCompleted: true);

        var response = await _client.PutAsJsonAsync($"/api/todos/{created.Id}", dto);
        var updated = await response.Content.ReadFromJsonAsync<TodoItemDto>();

        updated!.IsCompleted.Should().BeTrue();
        updated.CompletedAt.Should().NotBeNull();
    }

    // --- DELETE /api/todos/{id} ---

    [Fact]
    public async Task Delete_WithExistingItem_Returns204NoContent()
    {
        var created = await CreateTodoAsync("To Delete");

        var response = await _client.DeleteAsync($"/api/todos/{created.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Delete_WithNonExistingId_Returns404()
    {
        var response = await _client.DeleteAsync("/api/todos/99999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // --- Health ---

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // --- Helper ---

    private async Task<TodoItemDto> CreateTodoAsync(string title)
    {
        var dto = new CreateTodoDto(title, null);
        var response = await _client.PostAsJsonAsync("/api/todos", dto);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TodoItemDto>())!;
    }
}
