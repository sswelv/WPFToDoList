using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using WpfToDoList.Data;
using WpfToDoList.Models;

namespace WpfToDoList.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private List<TaskItem> _allTasks = new();

    public ObservableCollection<TaskItem> FilteredTasks { get; } = new();
    public ObservableCollection<Category> Categories { get; } = new();

    // Готовая красивая палитра цветов для категорий (без ручного ввода HEX)
    public List<string> ColorPalette { get; } = new()
    {
        "#3B82F6", // Синий
        "#6366F1", // Индиго
        "#8B5CF6", // Фиолетовый
        "#EC4899", // Розовый
        "#EF4444", // Красный
        "#F97316", // Оранжевый
        "#EAB308", // Жёлтый
        "#22C55E", // Зелёный
        "#14B8A6", // Бирюзовый
        "#64748B"  // Серый
    };

    public Array Priorities => Enum.GetValues(typeof(TaskPriority));
    public Array Statuses => Enum.GetValues(typeof(TodoStatus));

    public List<string> SortModes { get; } = new()
    {
        "Сначала ближайшие",
        "Сначала дальние",
        "По приоритету",
        "По алфавиту (А–Я)"
    };

    // Навигация и фильтры
    [ObservableProperty] private bool _isCategoriesView;
    [ObservableProperty] private string _currentHeader = "Все задачи";
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _selectedFilterMode = "Все задачи";
    [ObservableProperty] private string _selectedSortMode = "Сначала ближайшие";
    [ObservableProperty] private Category? _selectedFilterCategory;

    // Форма задачи
    [ObservableProperty] private TaskItem? _selectedTask;
    [ObservableProperty] private string _editTitle = string.Empty;
    [ObservableProperty] private string _editDescription = string.Empty;
    [ObservableProperty] private TaskPriority _editPriority = TaskPriority.Medium;
    [ObservableProperty] private TodoStatus _editStatus = TodoStatus.Planned;
    [ObservableProperty] private DateTime? _editDeadline;
    [ObservableProperty] private Category? _editCategory;
    [ObservableProperty] private bool _isEditingExisting;

    // Управление категориями
    [ObservableProperty] private Category? _selectedCategoryItem;
    [ObservableProperty] private string _categoryNameInput = string.Empty;
    [ObservableProperty] private string _categoryColorInput = "#3B82F6";

    public MainViewModel()
    {
        InitializeDatabase();
        LoadData();
    }

    private void InitializeDatabase()
    {
        try
        {
            using var db = new AppDbContext();
            db.Database.EnsureCreated();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка инициализации базы данных:\n{ex.Message}",
                "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadData()
    {
        try
        {
            using var db = new AppDbContext();
            var cats = db.Categories.OrderBy(c => c.Name).ToList();
            Categories.Clear();
            foreach (var c in cats) Categories.Add(c);

            _allTasks = db.Tasks.Include(t => t.Category).ToList();
            ApplyFiltersAndSort();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось загрузить данные:\n{ex.Message}",
                "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFiltersAndSort();
    partial void OnSelectedFilterModeChanged(string value) => ApplyFiltersAndSort();
    partial void OnSelectedSortModeChanged(string value) => ApplyFiltersAndSort();
    partial void OnSelectedFilterCategoryChanged(Category? value) => ApplyFiltersAndSort();

    partial void OnSelectedTaskChanged(TaskItem? value)
    {
        if (value == null) return;
        IsEditingExisting = true;
        EditTitle = value.Title;
        EditDescription = value.Description ?? string.Empty;
        EditPriority = value.Priority;
        EditStatus = value.Status;
        EditDeadline = value.Deadline;
        EditCategory = Categories.FirstOrDefault(c => c.Id == value.CategoryId);
    }

    partial void OnSelectedCategoryItemChanged(Category? value)
    {
        if (value == null) return;
        CategoryNameInput = value.Name;
        CategoryColorInput = ColorPalette.Contains(value.ColorHex) ? value.ColorHex : ColorPalette[0];
    }

    [RelayCommand]
    private void SetFilterMode(string mode)
    {
        IsCategoriesView = false;
        SelectedFilterCategory = null;
        SelectedFilterMode = mode;
        CurrentHeader = mode;
    }

    [RelayCommand]
    private void SelectCategoryFilter(Category? category)
    {
        if (category == null) return;
        IsCategoriesView = false;
        SelectedFilterMode = "Все задачи";
        SelectedFilterCategory = category;
        CurrentHeader = category.Name;
    }

    [RelayCommand]
    private void OpenCategoriesView()
    {
        IsCategoriesView = true;
    }

    [RelayCommand]
    private void CloseCategoriesView()
    {
        IsCategoriesView = false;
    }

    private void ApplyFiltersAndSort()
    {
        IEnumerable<TaskItem> query = _allTasks;

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            string s = SearchText.Trim();
            query = query.Where(t =>
                t.Title.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(t.Description) && t.Description.Contains(s, StringComparison.OrdinalIgnoreCase)));
        }

        if (SelectedFilterCategory != null)
        {
            query = query.Where(t => t.CategoryId == SelectedFilterCategory.Id);
        }

        var today = DateTime.Today;
        query = SelectedFilterMode switch
        {
            "На сегодня" => query.Where(t => t.Deadline.HasValue && t.Deadline.Value.Date == today),
            "На текущую неделю" => query.Where(t => t.Deadline.HasValue &&
                t.Deadline.Value.Date >= today && t.Deadline.Value.Date <= today.AddDays(7)),
            "Невыполненные" => query.Where(t => t.Status != TodoStatus.Completed && t.Status != TodoStatus.Cancelled),
            _ => query
        };

        query = SelectedSortMode switch
        {
            "Сначала ближайшие" => query.OrderBy(t => t.IsCompleted).ThenBy(t => t.Deadline ?? DateTime.MaxValue),
            "Сначала дальние" => query.OrderBy(t => t.IsCompleted).ThenByDescending(t => t.Deadline ?? DateTime.MinValue),
            "По приоритету" => query.OrderBy(t => t.IsCompleted).ThenByDescending(t => t.Priority),
            "По алфавиту (А–Я)" => query.OrderBy(t => t.IsCompleted).ThenBy(t => t.Title),
            _ => query
        };

        FilteredTasks.Clear();
        foreach (var item in query)
            FilteredTasks.Add(item);
    }

    [RelayCommand]
    private void PrepareNewTask()
    {
        IsCategoriesView = false;
        SelectedTask = null;
        IsEditingExisting = false;
        EditTitle = string.Empty;
        EditDescription = string.Empty;
        EditPriority = TaskPriority.Medium;
        EditStatus = TodoStatus.Planned;
        EditDeadline = DateTime.Today.AddDays(1);
        EditCategory = SelectedFilterCategory ?? Categories.FirstOrDefault();
    }

    [RelayCommand]
    private void SaveTask()
    {
        if (string.IsNullOrWhiteSpace(EditTitle))
        {
            MessageBox.Show("Укажите наименование задачи.",
                "Не заполнено поле", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (EditDeadline.HasValue && EditDeadline.Value.Date < DateTime.Today &&
            (!IsEditingExisting || SelectedTask?.Deadline != EditDeadline))
        {
            MessageBox.Show("Дата дедлайна не может быть в прошлом.",
                "Неверная дата", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new AppDbContext();
            if (IsEditingExisting && SelectedTask != null)
            {
                var task = db.Tasks.Find(SelectedTask.Id);
                if (task != null)
                {
                    task.Title = EditTitle.Trim();
                    task.Description = EditDescription?.Trim();
                    task.Priority = EditPriority;
                    task.Status = EditStatus;
                    task.Deadline = EditDeadline;
                    task.CategoryId = EditCategory?.Id;
                    task.CompletedAt = EditStatus == TodoStatus.Completed
                        ? (task.CompletedAt ?? DateTime.Now)
                        : null;
                    db.SaveChanges();
                }
            }
            else
            {
                db.Tasks.Add(new TaskItem
                {
                    Title = EditTitle.Trim(),
                    Description = EditDescription?.Trim(),
                    Priority = EditPriority,
                    Status = EditStatus,
                    Deadline = EditDeadline,
                    CategoryId = EditCategory?.Id,
                    CreatedAt = DateTime.Now,
                    CompletedAt = EditStatus == TodoStatus.Completed ? DateTime.Now : null
                });
                db.SaveChanges();
            }

            LoadData();
            PrepareNewTask();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при сохранении задачи:\n{ex.Message}",
                "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void DeleteTask(TaskItem? task)
    {
        var target = task ?? SelectedTask;
        if (target == null) return;

        var result = MessageBox.Show($"Удалить задачу «{target.Title}»?",
            "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;

        try
        {
            using var db = new AppDbContext();
            var entity = db.Tasks.Find(target.Id);
            if (entity != null)
            {
                db.Tasks.Remove(entity);
                db.SaveChanges();
            }
            LoadData();
            PrepareNewTask();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при удалении:\n{ex.Message}",
                "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void ToggleTaskCompleted(TaskItem? task)
    {
        if (task == null) return;
        try
        {
            using var db = new AppDbContext();
            var entity = db.Tasks.Find(task.Id);
            if (entity != null)
            {
                if (entity.Status == TodoStatus.Completed)
                {
                    entity.Status = TodoStatus.Planned;
                    entity.CompletedAt = null;
                }
                else
                {
                    entity.Status = TodoStatus.Completed;
                    entity.CompletedAt = DateTime.Now;
                }
                db.SaveChanges();
            }
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка обновления статуса:\n{ex.Message}",
                "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // --- Управление категориями ---

    [RelayCommand]
    private void AddCategory()
    {
        if (string.IsNullOrWhiteSpace(CategoryNameInput))
        {
            MessageBox.Show("Введите название категории.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new AppDbContext();
            db.Categories.Add(new Category
            {
                Name = CategoryNameInput.Trim(),
                ColorHex = CategoryColorInput
            });
            db.SaveChanges();
            CategoryNameInput = string.Empty;
            SelectedCategoryItem = null;
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка добавления категории:\n{ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void UpdateCategory()
    {
        if (SelectedCategoryItem == null || string.IsNullOrWhiteSpace(CategoryNameInput)) return;

        try
        {
            using var db = new AppDbContext();
            var cat = db.Categories.Find(SelectedCategoryItem.Id);
            if (cat != null)
            {
                cat.Name = CategoryNameInput.Trim();
                cat.ColorHex = CategoryColorInput;
                db.SaveChanges();
            }
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка обновления категории:\n{ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void DeleteCategory()
    {
        if (SelectedCategoryItem == null) return;

        try
        {
            using var db = new AppDbContext();
            bool hasTasks = db.Tasks.Any(t => t.CategoryId == SelectedCategoryItem.Id);
            if (hasTasks)
            {
                MessageBox.Show("Нельзя удалить категорию, пока в ней есть задачи.",
                    "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var cat = db.Categories.Find(SelectedCategoryItem.Id);
            if (cat != null)
            {
                db.Categories.Remove(cat);
                db.SaveChanges();
            }
            CategoryNameInput = string.Empty;
            SelectedCategoryItem = null;
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка удаления категории:\n{ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // --- Экспорт в CSV ---

    [RelayCommand]
    private void ExportToCsv()
    {
        var dialog = new SaveFileDialog
        {
            Filter = "CSV файлы (*.csv)|*.csv",
            FileName = $"Tasks_{DateTime.Now:yyyyMMdd_HHmm}.csv"
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("Наименование;Описание;Категория;Приоритет;Статус;Дедлайн;Дата завершения");

            foreach (var t in FilteredTasks)
            {
                sb.AppendLine($"{EscapeCsv(t.Title)};{EscapeCsv(t.Description ?? "")};{EscapeCsv(t.Category?.Name ?? "Без категории")};{t.Priority};{t.Status};{t.Deadline?.ToString("dd.MM.yyyy") ?? ""};{t.CompletedAt?.ToString("dd.MM.yyyy HH:mm") ?? ""}");
            }

            File.WriteAllText(dialog.FileName, sb.ToString(), new UTF8Encoding(true));
            MessageBox.Show("Список задач успешно сохранён в CSV.", "Готово",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при экспорте:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(';') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}