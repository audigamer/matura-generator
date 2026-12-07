using System.Security.Claims;
using MaturaGenerator.Models.ViewModels;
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

    [HttpGet]
    public async Task<IActionResult> History([FromQuery] ListFilterQuery filter)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var history = await testService.GetPagedUserHistoryAsync(userId, filter);
        return View(history);
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var details = await testService.GetSessionDetailsAsync(id, userId);
        if (details == null)
        {
            return NotFound();
        }

        return View(details);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDraft(Guid sessionId, int problemIndex, decimal answer)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var saved = await testService.SaveDraftAsync(sessionId, userId, problemIndex, answer);
        return Json(new { success = saved });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckProblem(Guid sessionId, int problemIndex, decimal answer)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await testService.CheckProblemAsync(sessionId, userId, problemIndex, answer);
        return Json(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Finish(Guid sessionId, bool timeExpired = false, [FromForm] Dictionary<int, decimal>? drafts = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await testService.FinishTestAsync(sessionId, userId, timeExpired, drafts);
        return Json(result);
    }
}
