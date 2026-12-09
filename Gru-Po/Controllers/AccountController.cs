using gru_po.Models;
using gru_po.Models.Requests;
using gru_po.Security;
using gru_po.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace gru_po.Controllers
{
    public class AccountController : SiteController
    {
        private readonly AccountService _accounts;

        public AccountController(AccountService accounts)
        {
            _accounts = accounts;
        }

        // ---------- Log in ----------
        [HttpGet]
        public IActionResult Login(string? returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(new LoginRequest());
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginRequest request, string? returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            if (!ModelState.IsValid) return View(request);

            var result = _accounts.Login(request);
            if (!result.Succeeded)
            {
                ModelState.AddModelError("", result.Error);
                request.Password = "";
                return View(request);
            }

            await SignInAsync(result.Value!);
            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? LocalRedirect(returnUrl)
                : RedirectToAction("Index", "Home");
        }

        // ---------- Sign up (patients only) ----------
        [HttpGet]
        public IActionResult Register() => View(new RegisterRequest());

        [HttpPost]
        public async Task<IActionResult> Register(RegisterRequest request)
        {
            if (!ModelState.IsValid) return View(request);

            var result = _accounts.Register(request);
            if (!result.Succeeded) return FailedForm(result, request);

            await SignInAsync(result.Value!);   // signed in straight away
            Notice("Welcome! Your account and patient record were created.");
            return RedirectToAction("Index", "Home");
        }

        // ---------- Log out ----------
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        // Shown when you are logged in but not allowed to open a page
        public IActionResult AccessDenied() => View();

        private Task SignInAsync(User user) =>
            HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                user.ToPrincipal(CookieAuthenticationDefaults.AuthenticationScheme));
    }
}
