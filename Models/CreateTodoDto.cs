namespace TodoApi.Models;

public class CreateTodoDto
{
    public string Title { get; set; } = string.Empty;
    public bool Completed { get; set; }
}
