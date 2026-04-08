namespace TaskBoard.API.Models.Entities;

public class Board
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;

    public int WorkspaceId { get; set; }
    public Workspace Workspace { get; set; } = null!;

    public List<TaskList> Lists { get; set; } = new();
}
