using System.Security.Claims;
using MaturaGenerator.Services;
using Microsoft.AspNetCore.Mvc;

namespace MaturaGenerator.Controllers;

public class TestController(ITestService testService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Start(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var testModel = await testService.StartTestAsync(id, userId);
        if (testModel == null)
        {
            return NotFound();
        }

        return View(testModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CheckProblem(Guid sessionId, int problemIndex, decimal answer)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = testService.CheckProblem(sessionId, userId, problemIndex, answer);
        return Json(result);
    }
}
