using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace WpfToDoList.Models;

public class TaskItem
{
    public int Id { get; set; }

    [Required]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public TodoStatus Status { get; set; } = TodoStatus.Planned;

    public DateTime? Deadline { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? CompletedAt { get; set; }

    public int? CategoryId { get; set; }
    public Category? Category { get; set; }

    // Удобное свойство для привязки CheckBox в списке
    public bool IsCompleted => Status == TodoStatus.Completed;
}