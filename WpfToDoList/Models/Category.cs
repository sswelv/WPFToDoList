using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace WpfToDoList.Models;

public class Category
{
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    // Цветовой маркер в формате HEX (например, #4CAF50)
    public string ColorHex { get; set; } = "#2196F3";

    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}