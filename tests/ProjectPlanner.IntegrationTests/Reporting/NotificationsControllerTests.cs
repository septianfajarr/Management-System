using System.Net;
using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Infrastructure.Persistence;
using ProjectPlanner.IntegrationTests.Database;
using ProjectPlanner.IntegrationTests.Infrastructure;
using ProjectPlanner.IntegrationTests.Support;

namespace ProjectPlanner.IntegrationTests.Reporting;

/// <summary>Integration test Notifications.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class NotificationsControllerTests : IClassFixture<ProjectPlannerApiFactory>
{
    private readonly ProjectPlannerApiFactory _factory;

    public NotificationsControllerTests(ProjectPlannerApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task List_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/notifications");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_MarkRead_AndMarkAllRead_WorksAndIsOwnerScoped()
    {
        var user = await TestData.CreateUserAsync(_factory.Services, "notif-user", GlobalRoles.Member);
        var other = await TestData.CreateUserAsync(_factory.Services, "notif-other", GlobalRoles.Member);

        var notificationId = await InsertNotificationAsync(user.Id, "task.assigned", "Ditugaskan", "Anda ditugaskan");
        await InsertNotificationAsync(other.Id, "task.assigned", "Other", "Other message");

        using var client = _factory.CreateClient();
        var token = await TestData.LoginAsync(_factory.Services, user);

        // list
        using var list = await client.SendAsync(TestData.CreateAuthorizedRequest(HttpMethod.Get, "/api/notifications", token));
        var listBody = await TestData.ReadJsonAsync(list);
        Assert.Equal("notification.list", listBody.GetProperty("code").GetString());
        Assert.Contains(listBody.GetProperty("data").EnumerateArray(), n => n.GetProperty("id").GetGuid() == notificationId);
        Assert.DoesNotContain(listBody.GetProperty("data").EnumerateArray(), n => n.GetProperty("title").GetString() == "Other");

        // mark read
        using var read = TestData.CreateAuthorizedRequest(HttpMethod.Patch, $"/api/notifications/{notificationId}/read", token);
        using var readResponse = await client.SendAsync(read);
        Assert.Equal(HttpStatusCode.OK, readResponse.StatusCode);
        var readBody = await TestData.ReadJsonAsync(readResponse);
        Assert.True(readBody.GetProperty("data").GetProperty("isRead").GetBoolean());

        // unreadOnly after read
        using var unread = await client.SendAsync(TestData.CreateAuthorizedRequest(HttpMethod.Get, "/api/notifications?unreadOnly=true", token));
        var unreadBody = await TestData.ReadJsonAsync(unread);
        Assert.DoesNotContain(unreadBody.GetProperty("data").EnumerateArray(), n => n.GetProperty("id").GetGuid() == notificationId);

        // read-all
        using var readAll = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/notifications/read-all", token);
        using var readAllResponse = await client.SendAsync(readAll);
        Assert.Equal(HttpStatusCode.OK, readAllResponse.StatusCode);

        // unknown / other-owner notification -> 404
        using var unknown = TestData.CreateAuthorizedRequest(HttpMethod.Patch, $"/api/notifications/{Guid.NewGuid()}/read", token);
        using var unknownResponse = await client.SendAsync(unknown);
        Assert.Equal(HttpStatusCode.NotFound, unknownResponse.StatusCode);
        var nfBody = await TestData.ReadJsonAsync(unknownResponse);
        Assert.Equal("notification.not_found", nfBody.GetProperty("code").GetString());
    }

    private async Task<Guid> InsertNotificationAsync(Guid userId, string type, string title, string message)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var notification = new Notification
        {
            UserId = userId,
            Type = type,
            Title = title,
            Message = message,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        context.Notifications.Add(notification);
        await context.SaveChangesAsync();
        return notification.Id;
    }
}
