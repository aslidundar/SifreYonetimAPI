using SifreYonetimAPI.Data;
using SifreYonetimAPI.Models;

namespace SifreYonetimAPI.Services;

public interface ILogService
{
    Task LogAsync(
        int? userId,
        string actionType,
        string entityType,
        int? entityId,
        string reason);
}

public class LogService : ILogService
{
    private readonly AppDbContext _context;

    public LogService(AppDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(
        int? userId,
        string actionType,
        string entityType,
        int? entityId,
        string reason)
    {
        var log = new AccessLog
        {
            UserId = userId,
            ActionType = actionType,
            EntityType = entityType,
            EntityId = entityId,
            Reason = reason,
            ActionAt = DateTime.Now
        };

        _context.AccessLogs.Add(log);
        await _context.SaveChangesAsync();
    }
}