using System;

namespace notatnik.Models;

public class Note
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public string FormattedDate => UpdatedAt.ToString("dd.MM.yyyy HH:mm");
}
