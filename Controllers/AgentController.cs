using LeadManagementSystem.Data;
using LeadManagementSystem.Services;
using Microsoft.AspNetCore.Mvc;

namespace LeadManagementSystem.Controllers;

public class AgentController : AppController
{
    private readonly AgentService _agent;
    public AgentController(AppDbContext db, AgentService agent) : base(db) => _agent = agent;

    // The chat lives in the floating widget on every page.
    public IActionResult Index() => RedirectToAction("Index", "Home");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask([FromForm] string? message)
    {
        var reply = await _agent.AskAsync(message ?? "", CurrentUserId, IsAdmin);
        return Json(reply);
    }
}
