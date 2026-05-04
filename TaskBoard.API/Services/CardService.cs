using Microsoft.EntityFrameworkCore;
using TaskBoard.API.Data;
using TaskBoard.API.Models.DTOs;
using TaskBoard.API.Models.Entities;

namespace TaskBoard.API.Services;

public class CardService
{
    private readonly AppDbContext _context;

    public CardService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> UserHasAccessToListAsync(int listId, int userId)
    {
        return await _context.TaskLists.AnyAsync(l => l.Id == listId && l.Board.Workspace.Members.Any(m => m.UserId == userId));
    }

    public async Task<bool> UserHasAccessToCardAsync(int cardId, int userId)
    {
        return await _context.Cards.AnyAsync(c => c.Id == cardId && c.List.Board.Workspace.Members.Any(m => m.UserId == userId));
    }

    public async Task<int?> GetBoardIdByCardIdAsync(int cardId)
    {
        return await _context.Cards.Where(c => c.Id == cardId).Select(c => (int?)c.List.BoardId).FirstOrDefaultAsync();
    }

    public async Task<int?> GetBoardIdByListIdAsync(int listId)
    {
        return await _context.TaskLists.Where(l => l.Id == listId).Select(l => (int?)l.BoardId).FirstOrDefaultAsync();
    }

    public async Task<CardResponseDto?> CreateCardAsync(int listId, int userId, CreateCardDto dto)
    {
        if (!await UserHasAccessToListAsync(listId, userId)) return null;

        var position = await _context.Cards.Where(c => c.ListId == listId).CountAsync();
        var card = new Card
        {
            Title = dto.Title,
            Description = dto.Description,
            DueDate = dto.DueDate,
            ListId = listId,
            Position = position
        };

        _context.Cards.Add(card);
        await _context.SaveChangesAsync();
        return ToDto(card);
    }

    public async Task<CardResponseDto?> GetCardAsync(int cardId, int userId)
    {
        if (!await UserHasAccessToCardAsync(cardId, userId)) return null;

        return await _context.Cards
            .Where(c => c.Id == cardId)
            .Select(c => new CardResponseDto
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                DueDate = c.DueDate,
                Position = c.Position,
                ListId = c.ListId,
                Comments = c.Comments.OrderByDescending(x => x.CreatedAt).Select(x => new CommentResponseDto
                {
                    Id = x.Id,
                    Content = x.Content,
                    CreatedAt = x.CreatedAt,
                    AuthorId = x.AuthorId,
                    AuthorUsername = x.Author.Username
                }).ToList(),
                Labels = c.CardLabels.Select(cl => new LabelResponseDto
                {
                    Id = cl.Label.Id,
                    Name = cl.Label.Name,
                    Color = cl.Label.Color
                }).ToList(),
                AssignedUsers = c.Assignments.Select(a => new UserMiniDto
                {
                    Id = a.User.Id,
                    Username = a.User.Username,
                    Email = a.User.Email
                }).ToList()
            })
            .FirstOrDefaultAsync();
    }

    public async Task<List<CardResponseDto>?> GetCardsByListAsync(int listId, int userId)
    {
        if (!await UserHasAccessToListAsync(listId, userId)) return null;

        return await _context.Cards
            .Where(c => c.ListId == listId)
            .OrderBy(c => c.Position)
            .Select(c => new CardResponseDto
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                DueDate = c.DueDate,
                Position = c.Position,
                ListId = c.ListId
            })
            .ToListAsync();
    }

    public async Task<bool> UpdateCardAsync(int cardId, int userId, UpdateCardDto dto)
    {
        var card = await _context.Cards.FirstOrDefaultAsync(c => c.Id == cardId && c.List.Board.Workspace.Members.Any(m => m.UserId == userId));
        if (card == null) return false;

        card.Title = dto.Title;
        card.Description = dto.Description;
        card.DueDate = dto.DueDate;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteCardAsync(int cardId, int userId)
    {
        var card = await _context.Cards.FirstOrDefaultAsync(c => c.Id == cardId && c.List.Board.Workspace.Members.Any(m => m.UserId == userId));
        if (card == null) return false;
        var listId = card.ListId;
        _context.Cards.Remove(card);
        await _context.SaveChangesAsync();
        await NormalizeCardPositionsAsync(listId);
        return true;
    }

    public async Task<bool> MoveCardAsync(int userId, MoveCardDto dto)
    {
        var card = await _context.Cards.FirstOrDefaultAsync(c => c.Id == dto.CardId && c.List.Board.Workspace.Members.Any(m => m.UserId == userId));
        if (card == null) return false;
        if (!await UserHasAccessToListAsync(dto.TargetListId, userId)) return false;

        var sourceListId = card.ListId;
        var targetCards = await _context.Cards
            .Where(c => c.ListId == dto.TargetListId && c.Id != card.Id)
            .OrderBy(c => c.Position)
            .ToListAsync();

        card.ListId = dto.TargetListId;
        var newPosition = Math.Clamp(dto.NewPosition, 0, targetCards.Count);
        targetCards.Insert(newPosition, card);

        for (var i = 0; i < targetCards.Count; i++) targetCards[i].Position = i;
        await _context.SaveChangesAsync();

        if (sourceListId != dto.TargetListId)
            await NormalizeCardPositionsAsync(sourceListId);

        return true;
    }

    public async Task<CommentResponseDto?> AddCommentAsync(int cardId, int userId, CreateCommentDto dto)
    {
        if (!await UserHasAccessToCardAsync(cardId, userId)) return null;

        var comment = new Comment { CardId = cardId, AuthorId = userId, Content = dto.Content, CreatedAt = DateTime.UtcNow };
        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();

        var user = await _context.Users.FindAsync(userId);
        return new CommentResponseDto
        {
            Id = comment.Id,
            Content = comment.Content,
            CreatedAt = comment.CreatedAt,
            AuthorId = comment.AuthorId,
            AuthorUsername = user?.Username ?? string.Empty
        };
    }

    public async Task<bool> DeleteCommentAsync(int commentId, int userId)
    {
        var comment = await _context.Comments.FirstOrDefaultAsync(c => c.Id == commentId && c.AuthorId == userId);
        if (comment == null) return false;
        _context.Comments.Remove(comment);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<LabelResponseDto?> CreateLabelAsync(int boardId, int userId, CreateLabelDto dto)
    {
        var hasAccess = await _context.Boards.AnyAsync(b => b.Id == boardId && b.Workspace.Members.Any(m => m.UserId == userId));
        if (!hasAccess) return null;

        var label = new Label { BoardId = boardId, Name = dto.Name, Color = dto.Color };
        _context.Labels.Add(label);
        await _context.SaveChangesAsync();
        return new LabelResponseDto { Id = label.Id, Name = label.Name, Color = label.Color };
    }

    public async Task<bool> AddLabelToCardAsync(int cardId, int labelId, int userId)
    {
        if (!await UserHasAccessToCardAsync(cardId, userId)) return false;
        var sameBoard = await _context.Labels.AnyAsync(l => l.Id == labelId && _context.Cards.Any(c => c.Id == cardId && c.List.BoardId == l.BoardId));
        if (!sameBoard) return false;
        if (await _context.CardLabels.AnyAsync(cl => cl.CardId == cardId && cl.LabelId == labelId)) return true;

        _context.CardLabels.Add(new CardLabel { CardId = cardId, LabelId = labelId });
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveLabelFromCardAsync(int cardId, int labelId, int userId)
    {
        if (!await UserHasAccessToCardAsync(cardId, userId)) return false;
        var link = await _context.CardLabels.FindAsync(cardId, labelId);
        if (link == null) return false;
        _context.CardLabels.Remove(link);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AssignUserAsync(int cardId, int targetUserId, int userId)
    {
        if (!await UserHasAccessToCardAsync(cardId, userId)) return false;
        var sameWorkspace = await _context.Cards.AnyAsync(c => c.Id == cardId && c.List.Board.Workspace.Members.Any(m => m.UserId == targetUserId));
        if (!sameWorkspace) return false;
        if (await _context.CardAssignments.AnyAsync(a => a.CardId == cardId && a.UserId == targetUserId)) return true;

        _context.CardAssignments.Add(new CardAssignment { CardId = cardId, UserId = targetUserId });
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UnassignUserAsync(int cardId, int targetUserId, int userId)
    {
        if (!await UserHasAccessToCardAsync(cardId, userId)) return false;
        var assignment = await _context.CardAssignments.FindAsync(cardId, targetUserId);
        if (assignment == null) return false;
        _context.CardAssignments.Remove(assignment);
        await _context.SaveChangesAsync();
        return true;
    }

    private static CardResponseDto ToDto(Card card)
    {
        return new CardResponseDto
        {
            Id = card.Id,
            Title = card.Title,
            Description = card.Description,
            DueDate = card.DueDate,
            Position = card.Position,
            ListId = card.ListId
        };
    }

    private async Task NormalizeCardPositionsAsync(int listId)
    {
        var cards = await _context.Cards.Where(c => c.ListId == listId).OrderBy(c => c.Position).ToListAsync();
        for (var i = 0; i < cards.Count; i++) cards[i].Position = i;
        await _context.SaveChangesAsync();
    }
}
