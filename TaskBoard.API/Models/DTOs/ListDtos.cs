namespace TaskBoard.API.Models.DTOs;

public class CreateListDto
{
    public string Title { get; set; } = string.Empty;
}

public class UpdateListDto
{
    public string Title { get; set; } = string.Empty;
}

public class ReorderListDto
{
    public int ListId { get; set; }
    public int NewPosition { get; set; }
}

public class ListResponseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Position { get; set; }
    public int BoardId { get; set; }
    public List<CardResponseDto> Cards { get; set; } = new();
}
