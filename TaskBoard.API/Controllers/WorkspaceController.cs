using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskBoard.API.Models.DTOs;
using TaskBoard.API.Services;

namespace TaskBoard.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class WorkspaceController : ControllerBase
{
    private readonly WorkspaceService _workspaceService;

    public WorkspaceController(WorkspaceService workspaceService)
    {
        _workspaceService = workspaceService;
    }

    private int GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim))
            throw new UnauthorizedAccessException("Utilisateur non authentifié.");

        return int.Parse(userIdClaim);
    }

    [HttpPost]
    public async Task<IActionResult> CreateWorkspace(CreateWorkspaceDto dto)
    {
        try
        {
            var userId = GetUserId();
            var result = await _workspaceService.CreateWorkspaceAsync(userId, dto);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetMyWorkspaces()
    {
        var userId = GetUserId();
        var result = await _workspaceService.GetUserWorkspacesAsync(userId);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetWorkspaceById(int id)
    {
        var userId = GetUserId();
        var result = await _workspaceService.GetWorkspaceByIdAsync(id, userId);

        if (result == null)
            return NotFound(new { message = "Workspace introuvable." });

        return Ok(result);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateWorkspace(int id, UpdateWorkspaceDto dto)
    {
        var userId = GetUserId();
        var updated = await _workspaceService.UpdateWorkspaceAsync(id, userId, dto);

        if (!updated)
            return NotFound(new { message = "Workspace introuvable ou accès refusé." });

        return Ok(new { message = "Workspace mis à jour." });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteWorkspace(int id)
    {
        var userId = GetUserId();
        var deleted = await _workspaceService.DeleteWorkspaceAsync(id, userId);

        if (!deleted)
            return NotFound(new { message = "Workspace introuvable ou accès refusé." });

        return Ok(new { message = "Workspace supprimé." });
    }
}
