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

    [Required] // NOT NULL
    public string Name { get; set; } = string.Empty;

    public string ColorHex { get; set; } = "#3B82F6";

    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>(); 
}