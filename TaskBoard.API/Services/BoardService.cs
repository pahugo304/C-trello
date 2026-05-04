using Microsoft.EntityFrameworkCore;
using TaskBoard.API.Data;
using TaskBoard.API.Models.DTOs;
using TaskBoard.API.Models.Entities;

namespace TaskBoard.API.Services;

public class BoardService
{
    private readonly AppDbContext _context;

    public BoardService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> UserHasAccessToWorkspaceAsync(int workspaceId, int userId)
    {
        return await _context.WorkspaceMembers.AnyAsync(wm => wm.WorkspaceId == workspaceId && wm.UserId == userId);
    }

    public async Task<bool> UserHasAccessToBoardAsync(int boardId, int userId)
    {
        return await _context.Boards.AnyAsync(b => b.Id == boardId && b.Workspace.Members.Any(m => m.UserId == userId));
    }

    public async Task<BoardResponseDto?> CreateBoardAsync(int workspaceId, int userId, CreateBoardDto dto)
    {
        if (!await UserHasAccessToWorkspaceAsync(workspaceId, userId))
            return null;

        var board = new Board { Title = dto.Title, WorkspaceId = workspaceId };
        _context.Boards.Add(board);
        await _context.SaveChangesAsync();

        return new BoardResponseDto { Id = board.Id, Title = board.Title, WorkspaceId = board.WorkspaceId };
    }

    public async Task<List<BoardResponseDto>> GetBoardsByWorkspaceAsync(int workspaceId, int userId)
    {
        if (!await UserHasAccessToWorkspaceAsync(workspaceId, userId))
            return new List<BoardResponseDto>();

        return await _context.Boards
            .Where(b => b.WorkspaceId == workspaceId)
            .OrderBy(b => b.Id)
            .Select(b => new BoardResponseDto { Id = b.Id, Title = b.Title, WorkspaceId = b.WorkspaceId })
            .ToListAsync();
    }

    public async Task<List<ListResponseDto>?> GetBoardContentAsync(int boardId, int userId)
    {
        if (!await UserHasAccessToBoardAsync(boardId, userId))
            return null;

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

    public async Task<bool> UpdateBoardAsync(int boardId, int userId, UpdateBoardDto dto)
    {
        var board = await _context.Boards.FirstOrDefaultAsync(b => b.Id == boardId && b.Workspace.Members.Any(m => m.UserId == userId));
        if (board == null) return false;
        board.Title = dto.Title;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteBoardAsync(int boardId, int userId)
    {
        var board = await _context.Boards.FirstOrDefaultAsync(b => b.Id == boardId && b.Workspace.Members.Any(m => m.UserId == userId));
        if (board == null) return false;
        _context.Boards.Remove(board);
        await _context.SaveChangesAsync();
        return true;
    }
}
