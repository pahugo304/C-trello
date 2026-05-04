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
public class ListController : ControllerBase
{
    private readonly ListService _listService;
    private readonly IHubContext<BoardHub> _hubContext;

    public ListController(ListService listService, IHubContext<BoardHub> hubContext)
    {
        _listService = listService;
        _hubContext = hubContext;
    }

    private int GetUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

    [HttpPost("boards/{boardId:int}/lists")]
    public async Task<IActionResult> CreateList(int boardId, CreateListDto dto)
    {
        var result = await _listService.CreateListAsync(boardId, GetUserId(), dto);
        if (result == null) return Forbid();
        await _hubContext.Clients.Group($"board-{boardId}").SendAsync("ListCreated", result);
        return Ok(result);
    }

    [HttpGet("boards/{boardId:int}/lists")]
    public async Task<IActionResult> GetLists(int boardId)
    {
        var result = await _listService.GetListsAsync(boardId, GetUserId());
        if (result == null) return Forbid();
        return Ok(result);
    }

    [HttpPut("lists/{listId:int}")]
    public async Task<IActionResult> UpdateList(int listId, UpdateListDto dto)
    {
        var boardId = await _listService.GetBoardIdByListIdAsync(listId);
        var updated = await _listService.UpdateListAsync(listId, GetUserId(), dto);
        if (!updated) return NotFound(new { message = "Liste introuvable ou accès refusé." });
        if (boardId.HasValue) await _hubContext.Clients.Group($"board-{boardId}").SendAsync("ListUpdated", listId, dto.Title);
        return Ok(new { message = "Liste mise à jour." });
    }

    [HttpDelete("lists/{listId:int}")]
    public async Task<IActionResult> DeleteList(int listId)
    {
        var boardId = await _listService.GetBoardIdByListIdAsync(listId);
        var deleted = await _listService.DeleteListAsync(listId, GetUserId());
        if (!deleted) return NotFound(new { message = "Liste introuvable ou accès refusé." });
        if (boardId.HasValue) await _hubContext.Clients.Group($"board-{boardId}").SendAsync("ListDeleted", listId);
        return Ok(new { message = "Liste supprimée." });
    }

    [HttpPut("lists/reorder")]
    public async Task<IActionResult> ReorderList(ReorderListDto dto)
    {
        var boardId = await _listService.GetBoardIdByListIdAsync(dto.ListId);
        var reordered = await _listService.ReorderListAsync(GetUserId(), dto);
        if (!reordered) return NotFound(new { message = "Liste introuvable ou accès refusé." });
        if (boardId.HasValue) await _hubContext.Clients.Group($"board-{boardId}").SendAsync("ListReordered", dto);
        return Ok(new { message = "Ordre des listes mis à jour." });
    }
}
