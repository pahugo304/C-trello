using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using TaskBoard.API.Hubs;
using TaskBoard.API.Models.DTOs;
using TaskBoard.API.Services;

namespace TaskBoard.API.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class BoardController : ControllerBase
{
    private readonly BoardService _boardService;
    private readonly IHubContext<BoardHub> _hubContext;

    public BoardController(BoardService boardService, IHubContext<BoardHub> hubContext)
    {
        _boardService = boardService;
        _hubContext = hubContext;
    }

    private int GetUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

    [HttpPost("workspaces/{workspaceId:int}/boards")]
    public async Task<IActionResult> CreateBoard(int workspaceId, CreateBoardDto dto)
    {
        var result = await _boardService.CreateBoardAsync(workspaceId, GetUserId(), dto);
        if (result == null) return Forbid();
        return Ok(result);
    }

    [HttpGet("workspaces/{workspaceId:int}/boards")]
    public async Task<IActionResult> GetBoards(int workspaceId)
    {
        var result = await _boardService.GetBoardsByWorkspaceAsync(workspaceId, GetUserId());
        return Ok(result);
    }

    [HttpGet("boards/{boardId:int}")]
    public async Task<IActionResult> GetBoardContent(int boardId)
    {
        var result = await _boardService.GetBoardContentAsync(boardId, GetUserId());
        if (result == null) return Forbid();
        return Ok(result);
    }

    [HttpPut("boards/{boardId:int}")]
    public async Task<IActionResult> UpdateBoard(int boardId, UpdateBoardDto dto)
    {
        var updated = await _boardService.UpdateBoardAsync(boardId, GetUserId(), dto);
        if (!updated) return NotFound(new { message = "Board introuvable ou accès refusé." });
        await _hubContext.Clients.Group($"board-{boardId}").SendAsync("BoardUpdated", boardId, dto.Title);
        return Ok(new { message = "Board mis à jour." });
    }

    [HttpDelete("boards/{boardId:int}")]
    public async Task<IActionResult> DeleteBoard(int boardId)
    {
        var deleted = await _boardService.DeleteBoardAsync(boardId, GetUserId());
        if (!deleted) return NotFound(new { message = "Board introuvable ou accès refusé." });
        await _hubContext.Clients.Group($"board-{boardId}").SendAsync("BoardDeleted", boardId);
        return Ok(new { message = "Board supprimé." });
    }
}
