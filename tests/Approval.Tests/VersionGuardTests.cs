using System.Net;
using Approval.Api;

namespace Approval.Tests;

public class VersionGuardTests
{
    private static void SetStoredVersion(ApiFixture app, string id, int version)
    {
        using var connection = app.Store.Open(); using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Requests SET Version=$version WHERE Id=$id";
        command.Parameters.AddWithValue("$version", version); command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }
    [Fact]
    public async Task Decision_requires_exactly_the_reviewed_version()
    {
        using var app = new ApiFixture(); using var maker = app.As("maker"); using var checker = app.As("checker", "Checker");
        var request = await app.Submit(maker);
        // Submission only ever writes version 1, so the stored version is moved ahead of the
        // checker's copy here. The guard must compare versions for equality: an older reviewed
        // version is as stale as a newer one.
        SetStoredVersion(app, request.Id, 2);
        Assert.Equal(HttpStatusCode.Conflict, (await ApiFixture.Decide(checker, request.Id, version: 1)).StatusCode);
        var stored = app.Store.Get(Guid.Parse(request.Id), new("maker", "demo"));
        Assert.Equal("Submitted", stored.State); Assert.Equal(2, stored.Version);
        Assert.Equal(1, app.Count("Audit")); Assert.Equal(0, app.Count("Decisions")); Assert.Equal(0, app.Count("Outbox"));
    }
}
