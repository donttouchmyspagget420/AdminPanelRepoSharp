using AdminPanelRepoSharp.Data;
using AdminPanelRepoSharp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdminPanelRepoSharp.Controllers;

[Authorize]
public class UserController : Controller
{
    private readonly AppDbContext _context;
    private readonly ILogger<UserController> _logger;

    public UserController(AppDbContext context, ILogger<UserController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var data = await _context.Users
            .AsNoTracking()
            .OrderByDescending(u => u.LastLogin)
            .ThenByDescending(u => u.Id)
            .ToListAsync(cancellationToken);

        return View(data);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Block(List<int>? Ids, CancellationToken cancellationToken)
    {
        var ids = NormalizeIds(Ids);
        if (ids.Count == 0)
        {
            return MissingSelection();
        }

        var affected = await _context.Users
            .Where(u => ids.Contains(u.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Status, UserStatus.Blocked), cancellationToken);

        SetOperationMessage("Block", affected, "user(s) blocked");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Unblock(List<int>? Ids, CancellationToken cancellationToken)
    {
        var ids = NormalizeIds(Ids);
        if (ids.Count == 0)
        {
            return MissingSelection();
        }

        var users = await _context.Users
            .Where(u => ids.Contains(u.Id))
            .ToListAsync(cancellationToken);

        if (users.Count == 0)
        {
            SetOperationMessage("Unblock", 0, "user(s) unblocked");
            return RedirectToAction(nameof(Index));
        }

        var pendingIds = await _context.EmailV
            .Where(v => ids.Contains(v.UserId))
            .Select(v => v.UserId)
            .ToListAsync(cancellationToken);

        foreach (var user in users)
        {
            user.Status = pendingIds.Contains(user.Id)
                ? UserStatus.Unverified
                : UserStatus.Active;
        }

        await _context.SaveChangesAsync(cancellationToken);
        SetOperationMessage("Unblock", users.Count, "user(s) unblocked");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Delete(List<int>? Ids, CancellationToken cancellationToken)
    {
        var ids = NormalizeIds(Ids);
        if (ids.Count == 0)
        {
            return MissingSelection();
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        await _context.EmailV
            .Where(v => ids.Contains(v.UserId))
            .ExecuteDeleteAsync(cancellationToken);

        var affected = await _context.Users
            .Where(u => ids.Contains(u.Id))
            .ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        SetOperationMessage("Delete", affected, "user(s) deleted");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> DeleteUnverified(CancellationToken cancellationToken)
    {
        var unverifiedIds = await _context.Users
            .Where(u => u.Status == UserStatus.Unverified)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        if (unverifiedIds.Count == 0)
        {
            TempData["ErrorMessage"] = "No unverified users found.";
            return RedirectToAction(nameof(Index));
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        await _context.EmailV
            .Where(v => unverifiedIds.Contains(v.UserId))
            .ExecuteDeleteAsync(cancellationToken);

        var affected = await _context.Users
            .Where(u => unverifiedIds.Contains(u.Id) && u.Status == UserStatus.Unverified)
            .ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        SetOperationMessage("Delete unverified", affected, "unverified user(s) deleted");
        return RedirectToAction(nameof(Index));
    }

    private static List<int> NormalizeIds(List<int>? ids)
    {
        return ids is null
            ? new List<int>()
            : ids.Where(id => id > 0).Distinct().ToList();
    }

    private IActionResult MissingSelection()
    {
        TempData["ErrorMessage"] = "Please select at least one user.";
        return RedirectToAction(nameof(Index));
    }

    private void SetOperationMessage(string operation, int affected, string description)
    {
        if (affected > 0)
        {
            TempData["SuccessMessage"] = $"{operation}: {affected} {description}.";
            _logger.LogInformation("Administrative action {Operation} affected {Count} row(s).", operation, affected);
        }
        else
        {
            TempData["ErrorMessage"] = $"{operation}: no matching users were affected.";
        }
    }
}
