namespace TaskBoard.API.Models.DTOs;

public class CreateBoardDto
{
    public string Title { get; set; } = string.Empty;
}

public class UpdateBoardDto
{
    public string Title { get; set; } = string.Empty;
}

public class BoardResponseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int WorkspaceId { get; set; }
}
