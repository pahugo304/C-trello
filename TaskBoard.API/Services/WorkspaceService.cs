using Microsoft.EntityFrameworkCore;
using TaskBoard.API.Data;
using TaskBoard.API.Models.DTOs;
using TaskBoard.API.Models.Entities;

namespace TaskBoard.API.Services;

public class WorkspaceService
{
    private readonly AppDbContext _context;

    public WorkspaceService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<WorkspaceResponseDto> CreateWorkspaceAsync(int userId, CreateWorkspaceDto dto)
    {
        var workspace = new Workspace
        {
            Name = dto.Name,
            OwnerId = userId
        };

        _context.Workspaces.Add(workspace);
        await _context.SaveChangesAsync();

        var member = new WorkspaceMember
        {
            WorkspaceId = workspace.Id,
            UserId = userId,
            Role = "Owner"
        };

        _context.WorkspaceMembers.Add(member);
        await _context.SaveChangesAsync();

        return new WorkspaceResponseDto
        {
            Id = workspace.Id,
            Name = workspace.Name,
            OwnerId = workspace.OwnerId
        };
    }

    public async Task<List<WorkspaceResponseDto>> GetUserWorkspacesAsync(int userId)
    {
        return await _context.WorkspaceMembers
            .Where(wm => wm.UserId == userId)
            .Select(wm => new WorkspaceResponseDto
            {
                Id = wm.Workspace.Id,
                Name = wm.Workspace.Name,
                OwnerId = wm.Workspace.OwnerId
            })
            .ToListAsync();
    }

    public async Task<WorkspaceResponseDto?> GetWorkspaceByIdAsync(int workspaceId, int userId)
    {
        var workspace = await _context.Workspaces
            .Where(w => w.Id == workspaceId && w.Members.Any(m => m.UserId == userId))
            .Select(w => new WorkspaceResponseDto
            {
                Id = w.Id,
                Name = w.Name,
                OwnerId = w.OwnerId
            })
            .FirstOrDefaultAsync();

        return workspace;
    }

    public async Task<bool> UpdateWorkspaceAsync(int workspaceId, int userId, UpdateWorkspaceDto dto)
    {
        var workspace = await _context.Workspaces
            .FirstOrDefaultAsync(w => w.Id == workspaceId && w.OwnerId == userId);

        if (workspace == null)
            return false;

        workspace.Name = dto.Name;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteWorkspaceAsync(int workspaceId, int userId)
    {
        var workspace = await _context.Workspaces
            .FirstOrDefaultAsync(w => w.Id == workspaceId && w.OwnerId == userId);

        if (workspace == null)
            return false;

        _context.Workspaces.Remove(workspace);
        await _context.SaveChangesAsync();
        return true;
    }
}
