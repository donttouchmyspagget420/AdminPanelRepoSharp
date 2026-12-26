using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using AdminPanelRepoSharp.Models;
using AdminPanelRepoSharp.Data;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;

namespace AdminPanelRepoSharp.Controllers;

public class AuthController : Controller
{
    public readonly AppDbContext _context;

    private readonly PasswordHasher<User> _passwordHasher;

    private async Task<bool> VerifyHash(User user, string hash, string plain_password)
    {
        var res = _passwordHasher.VerifyHashedPassword(user, hash, plain_password);

        switch (res)
        {
            case PasswordVerificationResult.Failed:
                return false;

            case PasswordVerificationResult.SuccessRehashNeeded:
                // Password is valid, but uses older parameters/format.
                // Rehash and persist the updated hash.
                user.Password = _passwordHasher.HashPassword(user, plain_password);
                await _context.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(u => u.SetProperty(s => s.Password, user.Password));
                await _context.SaveChangesAsync();
                return true;

            case PasswordVerificationResult.Success:
                return true;

            default:
                return false;
        }
    }

    public AuthController(AppDbContext context, PasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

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
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            TempData["ErrorMessage"] = "all fields are required";
            return RedirectToAction(nameof(Register));
        }

        var user = _context.Users.FirstOrDefault(u => u.Email == email);

        if (user == null || await VerifyHash(user, user.Password, password))
        {
            TempData["ErrorMessage"] = "incorrect password or login";
            return RedirectToAction(nameof(Register));
        }

        var claims = new List<Claim>
        {
          new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
          new Claim(ClaimTypes.Name, user.Name),
          new Claim(ClaimTypes.Email, user.Email),
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        return RedirectToAction(nameof(UserController.Index));
    }

    [HttpPost]
    public async Task<IActionResult> Register(string name, string surname, string email, string password, string confirm_password)
    {
        string fullname = name + " " + surname;
        if (string.IsNullOrWhiteSpace(fullname) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(confirm_password))
        {
            TempData["ErrorMessage"] = "all fields are required";
            return RedirectToAction(nameof(Register));
        }

        var exists = await _context.Users.AnyAsync(u => u.Email == email);

        if (exists)
        {
            TempData["ErrorMessage"] = "user already exist";
            return RedirectToAction(nameof(Register));
        }

        if (password != confirm_password)
        {
            TempData["ErrorMessage"] = "pasword fields have to match";
            return RedirectToAction(nameof(Register));
        }

        var user = new User
        {
            Name = fullname.Trim(),
            Email = email.Trim(),
            Password = password,
            Status = UserStatus.Unverified,
            LastLogin = DateTime.Now
        };

        _passwordHasher.HashPassword(user, password);

        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(UserController.Index));
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(UserController.Index));
    }


    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
