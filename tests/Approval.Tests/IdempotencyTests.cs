using Approval.Api;
using Microsoft.Data.Sqlite;

namespace Approval.Tests;

public class IdempotencyTests
{
    private static void StoreResult(ApiFixture app, string org, string actor, string key, string requestId)
    {
        using var connection = app.Store.Open(); using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Decisions VALUES($org,$actor,$key,$id,1,'Approved',2,$event)";
        command.Parameters.AddWithValue("$org", org); command.Parameters.AddWithValue("$actor", actor);
        command.Parameters.AddWithValue("$key", key); command.Parameters.AddWithValue("$id", requestId);
        command.Parameters.AddWithValue("$event", Guid.NewGuid().ToString());
        command.ExecuteNonQuery();
    }
    [Fact]
    public void Decisions_keep_one_result_per_organization_actor_and_key()
    {
        using var app = new ApiFixture();
        var first = app.Store.Submit(new("maker", "demo"), "Enable a feature flag");
        var second = app.Store.Submit(new("maker", "demo"), "Rotate the demo signing key");
        var elsewhere = app.Store.Submit(new("maker", "other-org"), "Enable a feature flag");
        StoreResult(app, "demo", "checker", "shared-key", first.Id);
        // One stored result per key, so a second row for the same actor cannot contradict it.
        Assert.Throws<SqliteException>(() => StoreResult(app, "demo", "checker", "shared-key", second.Id));
        // Keys are scoped to organization and actor, not global to the key string.
        StoreResult(app, "demo", "other-checker", "shared-key", first.Id);
        StoreResult(app, "other-org", "checker", "shared-key", elsewhere.Id);
        Assert.Equal(3, app.Count("Decisions"));
    }
}
