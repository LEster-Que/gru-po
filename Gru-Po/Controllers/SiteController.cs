using gru_po.Security;
using gru_po.Services;
using Microsoft.AspNetCore.Mvc;

namespace gru_po.Controllers
{
    // Shared by the controllers that need to know who is logged in or report results
    public abstract class SiteController : Controller
    {
        // Who is using the site (read from the login cookie)
        protected CurrentUser Me => User.ToCurrentUser();

        // Messages shown once at the top of the next page
        protected void Notice(string message) => TempData["Message"] = message;
        protected void Warn(string message) => TempData["Error"] = message;

        // A failed result on a page that shows one thing: 404, access denied, or a plain error
        protected IActionResult ShowFailure(Result result) => result.Kind switch
        {
            ErrorKind.NotFound => NotFound(),
            ErrorKind.Forbidden => Forbid(),
            _ => BadRequest(result.Error)
        };

        // A failed result after a form was submitted: show the form again with the message,
        // unless it is a "not found" / "not allowed" problem.
        protected IActionResult FailedForm(Result result, object model)
        {
            if (result.Kind is ErrorKind.Validation or ErrorKind.Conflict or ErrorKind.Unauthorized)
            {
                ModelState.AddModelError("", result.Error);
                return View(model);
            }
            return ShowFailure(result);
        }
    }
}
