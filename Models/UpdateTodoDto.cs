namespace TodoApi.Models;

public class UpdateTodoDto
{
    public string Title { get; set; } = string.Empty;
    public bool Completed { get; set; }
}
