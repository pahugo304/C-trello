namespace TaskBoard.API.Models.Entities;

public class Workspace
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public int OwnerId { get; set; }
    public User Owner { get; set; } = null!;

    public List<WorkspaceMember> Members { get; set; } = new();
    public List<Board> Boards { get; set; } = new();
}
