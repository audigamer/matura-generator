using System.Security.Claims;
using MaturaGenerator.Services;
using Microsoft.AspNetCore.Mvc;

namespace MaturaGenerator.Controllers;

public class MatchController(IMatchService matchService) : Controller
{
    [HttpGet]
    public IActionResult Lobby()
    {
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Arena(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var model = await matchService.GetArenaAsync(id, userId);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDraft(Guid matchId, int problemIndex, decimal answer)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var saved = await matchService.SaveDraftAsync(matchId, userId, problemIndex, answer);
        return Json(new { success = saved });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckProblem(Guid matchId, int problemIndex, decimal answer)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await matchService.CheckProblemAsync(matchId, userId, problemIndex, answer);
        return Json(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Finish(Guid matchId, bool timeExpired = false, [FromForm] Dictionary<int, decimal>? drafts = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await matchService.FinishPlayerAsync(matchId, userId, timeExpired, drafts);
        return Json(result);
    }
}
