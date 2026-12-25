using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using AdminPanelRepoSharp.Models;
using AdminPanelRepoSharp.Data;
using Microsoft.EntityFrameworkCore;

namespace AdminPanelRepoSharp.Controllers;

public class UserController : Controller
{
    public readonly AppDbContext _context;

    public UserController(AppDbContext context)
    {
        _context = context;
    }


    public async Task<IActionResult> Index()
    {
        var data = await _context.Users.OrderByDescending(u => u.LastLogin)
        .ThenByDescending(u => u.LastLogin).ToListAsync();
        return View(data);
    }

    [HttpPost]
    public async Task<IActionResult> Block(List<int> Ids)
    {
        int affected = 0;

        if (Ids.Any())
        {
            affected = await _context.Users.Where(u => Ids.Contains(u.Id)).ExecuteUpdateAsync(u => u.SetProperty(s => s.Status, "blocked"));
        }

        TempData["Success"] = $"Block: {affected} rows affected";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Unblock(List<int> Ids)
    {
        int affected = 0;

        if (Ids.Any())
        {
            affected = await _context.Users.Where(u => Ids.Contains(u.Id)).ExecuteUpdateAsync(u => u.SetProperty(s => s.Status, "active"));
        }

        TempData["Success"] = $"Unblock: {affected} rows affected";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(List<int> Ids)
    {
        int affected = 0;

        if (Ids.Any())
        {
            affected = await _context.Users.Where(u => Ids.Contains(u.Id)).ExecuteDeleteAsync();
        }

        TempData["Success"] = $"Delete: {affected} rows affected";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteUnverified()
    {
        int affected = await _context.Users.Where(u => u.Status == "unverified").ExecuteDeleteAsync();

        TempData["Success"] = $"DeleteUnverified: {affected} rows affected";

        return RedirectToAction(nameof(Index));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
