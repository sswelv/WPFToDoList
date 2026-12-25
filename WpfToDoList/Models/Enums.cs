using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfToDoList.Models;

public enum TaskPriority // перечисление приоритетов
{
    Low = 0,
    Medium = 1,
    High = 2
}

public enum TodoStatus // пересичление статусов
{
    Planned = 0,
    InProgress = 1,
    Completed = 2,
    Cancelled = 3
}
