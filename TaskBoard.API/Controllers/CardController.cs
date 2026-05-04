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
public class CardController : ControllerBase
{
    private readonly CardService _cardService;
    private readonly IHubContext<BoardHub> _hubContext;

    public CardController(CardService cardService, IHubContext<BoardHub> hubContext)
    {
        _cardService = cardService;
        _hubContext = hubContext;
    }

    private int GetUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

    [HttpPost("lists/{listId:int}/cards")]
    public async Task<IActionResult> CreateCard(int listId, CreateCardDto dto)
    {
        var result = await _cardService.CreateCardAsync(listId, GetUserId(), dto);
        if (result == null) return Forbid();
        var boardId = await _cardService.GetBoardIdByListIdAsync(listId);
        if (boardId.HasValue) await _hubContext.Clients.Group($"board-{boardId}").SendAsync("CardCreated", result);
        return Ok(result);
    }

    [HttpGet("lists/{listId:int}/cards")]
    public async Task<IActionResult> GetCardsByList(int listId)
    {
        var result = await _cardService.GetCardsByListAsync(listId, GetUserId());
        if (result == null) return Forbid();
        return Ok(result);
    }

    [HttpGet("cards/{cardId:int}")]
    public async Task<IActionResult> GetCard(int cardId)
    {
        var result = await _cardService.GetCardAsync(cardId, GetUserId());
        if (result == null) return NotFound(new { message = "Carte introuvable ou accès refusé." });
        return Ok(result);
    }

    [HttpPut("cards/{cardId:int}")]
    public async Task<IActionResult> UpdateCard(int cardId, UpdateCardDto dto)
    {
        var boardId = await _cardService.GetBoardIdByCardIdAsync(cardId);
        var updated = await _cardService.UpdateCardAsync(cardId, GetUserId(), dto);
        if (!updated) return NotFound(new { message = "Carte introuvable ou accès refusé." });
        if (boardId.HasValue) await _hubContext.Clients.Group($"board-{boardId}").SendAsync("CardUpdated", cardId);
        return Ok(new { message = "Carte mise à jour." });
    }

    [HttpDelete("cards/{cardId:int}")]
    public async Task<IActionResult> DeleteCard(int cardId)
    {
        var boardId = await _cardService.GetBoardIdByCardIdAsync(cardId);
        var deleted = await _cardService.DeleteCardAsync(cardId, GetUserId());
        if (!deleted) return NotFound(new { message = "Carte introuvable ou accès refusé." });
        if (boardId.HasValue) await _hubContext.Clients.Group($"board-{boardId}").SendAsync("CardDeleted", cardId);
        return Ok(new { message = "Carte supprimée." });
    }

    [HttpPut("cards/move")]
    public async Task<IActionResult> MoveCard(MoveCardDto dto)
    {
        var boardId = await _cardService.GetBoardIdByCardIdAsync(dto.CardId);
        var moved = await _cardService.MoveCardAsync(GetUserId(), dto);
        if (!moved) return NotFound(new { message = "Carte ou liste cible introuvable, ou accès refusé." });
        if (boardId.HasValue) await _hubContext.Clients.Group($"board-{boardId}").SendAsync("CardMoved", dto);
        return Ok(new { message = "Carte déplacée." });
    }

    [HttpPost("cards/{cardId:int}/comments")]
    public async Task<IActionResult> AddComment(int cardId, CreateCommentDto dto)
    {
        var result = await _cardService.AddCommentAsync(cardId, GetUserId(), dto);
        if (result == null) return NotFound(new { message = "Carte introuvable ou accès refusé." });
        var boardId = await _cardService.GetBoardIdByCardIdAsync(cardId);
        if (boardId.HasValue) await _hubContext.Clients.Group($"board-{boardId}").SendAsync("CommentAdded", cardId, result);
        return Ok(result);
    }

    [HttpDelete("comments/{commentId:int}")]
    public async Task<IActionResult> DeleteComment(int commentId)
    {
        var deleted = await _cardService.DeleteCommentAsync(commentId, GetUserId());
        if (!deleted) return NotFound(new { message = "Commentaire introuvable ou accès refusé." });
        return Ok(new { message = "Commentaire supprimé." });
    }

    [HttpPost("boards/{boardId:int}/labels")]
    public async Task<IActionResult> CreateLabel(int boardId, CreateLabelDto dto)
    {
        var result = await _cardService.CreateLabelAsync(boardId, GetUserId(), dto);
        if (result == null) return Forbid();
        await _hubContext.Clients.Group($"board-{boardId}").SendAsync("LabelCreated", result);
        return Ok(result);
    }

    [HttpPost("cards/{cardId:int}/labels/{labelId:int}")]
    public async Task<IActionResult> AddLabelToCard(int cardId, int labelId)
    {
        var boardId = await _cardService.GetBoardIdByCardIdAsync(cardId);
        var ok = await _cardService.AddLabelToCardAsync(cardId, labelId, GetUserId());
        if (!ok) return NotFound(new { message = "Carte ou label introuvable, ou accès refusé." });
        if (boardId.HasValue) await _hubContext.Clients.Group($"board-{boardId}").SendAsync("CardLabelAdded", cardId, labelId);
        return Ok(new { message = "Label ajouté." });
    }

    [HttpDelete("cards/{cardId:int}/labels/{labelId:int}")]
    public async Task<IActionResult> RemoveLabelFromCard(int cardId, int labelId)
    {
        var ok = await _cardService.RemoveLabelFromCardAsync(cardId, labelId, GetUserId());
        if (!ok) return NotFound(new { message = "Association label/carte introuvable ou accès refusé." });
        return Ok(new { message = "Label retiré." });
    }

    [HttpPost("cards/{cardId:int}/assign/{userId:int}")]
    public async Task<IActionResult> AssignUser(int cardId, int userId)
    {
        var ok = await _cardService.AssignUserAsync(cardId, userId, GetUserId());
        if (!ok) return NotFound(new { message = "Carte ou utilisateur introuvable, ou accès refusé." });
        return Ok(new { message = "Utilisateur assigné." });
    }

    [HttpDelete("cards/{cardId:int}/assign/{userId:int}")]
    public async Task<IActionResult> UnassignUser(int cardId, int userId)
    {
        var ok = await _cardService.UnassignUserAsync(cardId, userId, GetUserId());
        if (!ok) return NotFound(new { message = "Assignation introuvable ou accès refusé." });
        return Ok(new { message = "Utilisateur retiré." });
    }
}
