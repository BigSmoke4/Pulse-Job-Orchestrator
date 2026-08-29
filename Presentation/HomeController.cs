using Microsoft.AspNetCore.Mvc;

namespace Pulse.Presentation;

/// <summary>
/// Exists solely as the target for UseExceptionHandler("/Home/Error") -
/// renders the shared, stack-trace-free error page.
/// </summary>
public class HomeController : Controller
{
    public IActionResult Error() => View("~/Views/Shared/Error.cshtml");
}
