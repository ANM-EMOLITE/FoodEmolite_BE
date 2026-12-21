using System.Text.Json.Nodes;

namespace FoodEmolite.Application.ExternalService.Interfaces;

public interface IChatModelClient
{
    bool IsConfigured { get; }

    /// <summary>Gọi mô hình và trả về nguyên tin nhắn assistant (gồm cả tool_calls nếu có).</summary>
    Task<JsonObject> CompleteAsync(JsonArray messages, JsonArray tools, CancellationToken cancellationToken);
}
