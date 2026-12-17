namespace GoSound.Core.DTOs;

// Owner-only queries deliberately return NotFound for inaccessible content.
public enum ServiceStatus
{
    Success,
    NotFound,
    Invalid
}

public record SaveResult(ServiceStatus Status, int PodcastId = 0, string? Error = null);
