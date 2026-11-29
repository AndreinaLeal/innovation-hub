using System.Text.Json.Serialization;

namespace InnovationHub.Api.Models;

public class Session
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [JsonIgnore]
    public string TokenHash { get; set; } = "";

    public string UserId { get; set; } = "";
    public User User { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }
}
