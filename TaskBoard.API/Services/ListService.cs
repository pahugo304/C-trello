using Microsoft.EntityFrameworkCore;
using TaskBoard.API.Data;
using TaskBoard.API.Models.DTOs;
using TaskBoard.API.Models.Entities;

namespace TaskBoard.API.Services;

public class ListService
{
    private readonly AppDbContext _context;

    public ListService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> UserHasAccessToBoardAsync(int boardId, int userId)
    {
        return await _context.Boards.AnyAsync(b => b.Id == boardId && b.Workspace.Members.Any(m => m.UserId == userId));
    }

    public async Task<ListResponseDto?> CreateListAsync(int boardId, int userId, CreateListDto dto)
    {
        if (!await UserHasAccessToBoardAsync(boardId, userId)) return null;

        var position = await _context.TaskLists.Where(l => l.BoardId == boardId).CountAsync();
        var list = new TaskList { Title = dto.Title, BoardId = boardId, Position = position };
        _context.TaskLists.Add(list);
        await _context.SaveChangesAsync();

        return new ListResponseDto { Id = list.Id, Title = list.Title, Position = list.Position, BoardId = list.BoardId };
    }

    public async Task<List<ListResponseDto>?> GetListsAsync(int boardId, int userId)
    {
        if (!await UserHasAccessToBoardAsync(boardId, userId)) return null;

        return await _context.TaskLists
            .Where(l => l.BoardId == boardId)
            .OrderBy(l => l.Position)
            .Select(l => new ListResponseDto
            {
                Id = l.Id,
                Title = l.Title,
                Position = l.Position,
                BoardId = l.BoardId,
                Cards = l.Cards.OrderBy(c => c.Position).Select(c => new CardResponseDto
                {
                    Id = c.Id,
                    Title = c.Title,
                    Description = c.Description,
                    DueDate = c.DueDate,
                    Position = c.Position,
                    ListId = c.ListId
                }).ToList()
            })
            .ToListAsync();
    }

    public async Task<bool> UpdateListAsync(int listId, int userId, UpdateListDto dto)
    {
        var list = await _context.TaskLists.FirstOrDefaultAsync(l => l.Id == listId && l.Board.Workspace.Members.Any(m => m.UserId == userId));
        if (list == null) return false;
        list.Title = dto.Title;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<int?> GetBoardIdByListIdAsync(int listId)
    {
        return await _context.TaskLists.Where(l => l.Id == listId).Select(l => (int?)l.BoardId).FirstOrDefaultAsync();
    }

    public async Task<bool> DeleteListAsync(int listId, int userId)
    {
        var list = await _context.TaskLists.FirstOrDefaultAsync(l => l.Id == listId && l.Board.Workspace.Members.Any(m => m.UserId == userId));
        if (list == null) return false;
        var boardId = list.BoardId;
        _context.TaskLists.Remove(list);
        await _context.SaveChangesAsync();
        await NormalizeListPositionsAsync(boardId);
        return true;
    }

    public async Task<bool> ReorderListAsync(int userId, ReorderListDto dto)
    {
        var list = await _context.TaskLists.FirstOrDefaultAsync(l => l.Id == dto.ListId && l.Board.Workspace.Members.Any(m => m.UserId == userId));
        if (list == null) return false;

        var lists = await _context.TaskLists.Where(l => l.BoardId == list.BoardId).OrderBy(l => l.Position).ToListAsync();
        lists.Remove(list);
        var newPosition = Math.Clamp(dto.NewPosition, 0, lists.Count);
        lists.Insert(newPosition, list);

        for (var i = 0; i < lists.Count; i++) lists[i].Position = i;
        await _context.SaveChangesAsync();
        return true;
    }

    private async Task NormalizeListPositionsAsync(int boardId)
    {
        var lists = await _context.TaskLists.Where(l => l.BoardId == boardId).OrderBy(l => l.Position).ToListAsync();
        for (var i = 0; i < lists.Count; i++) lists[i].Position = i;
        await _context.SaveChangesAsync();
    }
}
