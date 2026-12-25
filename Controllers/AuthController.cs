using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using AdminPanelRepoSharp.Models;

namespace AdminPanelRepoSharp.Controllers;

public class AuthController : Controller
{
    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(string email, string password)
    {
        return RedirectToAction(nameof(UserController.Index));
    }

    [HttpPost]
    public async Task<IActionResult> Register(string name, string surname, string email, string password, string confirm_password)
    {
        return RedirectToAction(nameof(UserController.Index));
    }


    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
