using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using WpfToDoList.Data;
using WpfToDoList.Models;

namespace WpfToDoList.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private List<TaskItem> _allTasks = new();

    public ObservableCollection<TaskItem> FilteredTasks { get; } = new();
    public ObservableCollection<Category> Categories { get; } = new();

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
    [ObservableProperty] private DateTime? _editDeadline;
    [ObservableProperty] private Category? _editCategory;
    [ObservableProperty] private string _editCategoryText = string.Empty;
    [ObservableProperty] private bool _isEditingExisting;

    // Управление категориями
    [ObservableProperty] private Category? _selectedCategoryItem;
    [ObservableProperty] private string _categoryNameInput = string.Empty;
    [ObservableProperty] private string _categoryColorInput = "#3B82F6";

    public MainViewModel()
    {
        InitializeDatabase();
        LoadData();
        PrepareNewTask();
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

            int? selectedFilterCatId = SelectedFilterCategory?.Id;

            var cats = db.Categories.AsNoTracking().OrderBy(c => c.Name).ToList();
            Categories.Clear();
            foreach (var c in cats) Categories.Add(c);

            if (selectedFilterCatId.HasValue)
            {
                SelectedFilterCategory = Categories.FirstOrDefault(c => c.Id == selectedFilterCatId.Value);
                if (SelectedFilterCategory == null)
                    CurrentHeader = SelectedFilterMode;
            }

            _allTasks = db.Tasks.AsNoTracking().Include(t => t.Category).ToList();
            ApplyFiltersAndSort();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось загрузить данные из базы:\n{ex.Message}",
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
        EditDeadline = value.Deadline;
        EditCategory = Categories.FirstOrDefault(c => c.Id == value.CategoryId);
        EditCategoryText = EditCategory?.Name ?? string.Empty;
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
    private void OpenCategoriesView() => IsCategoriesView = true;

    [RelayCommand]
    private void CloseCategoriesView() => IsCategoriesView = false;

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
        EditDeadline = DateTime.Today.AddDays(1);
        EditCategory = SelectedFilterCategory ?? Categories.FirstOrDefault();
        EditCategoryText = EditCategory?.Name ?? string.Empty;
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

            // Если пользователь ввёл новое название категории — создаём её в БД автоматически
            int? resolvedCategoryId = null;
            string catName = EditCategoryText?.Trim() ?? string.Empty;

            if (!string.IsNullOrEmpty(catName))
            {
                var existingCat = db.Categories
                    .AsEnumerable()
                    .FirstOrDefault(c => string.Equals(c.Name, catName, StringComparison.OrdinalIgnoreCase));

                if (existingCat != null)
                {
                    resolvedCategoryId = existingCat.Id;
                }
                else
                {
                    int catCount = db.Categories.Count();
                    var newCat = new Category
                    {
                        Name = catName,
                        ColorHex = ColorPalette[catCount % ColorPalette.Count]
                    };
                    db.Categories.Add(newCat);
                    db.SaveChanges();
                    resolvedCategoryId = newCat.Id;
                }
            }

            if (IsEditingExisting && SelectedTask != null)
            {
                var task = db.Tasks.Find(SelectedTask.Id);
                if (task != null)
                {
                    task.Title = EditTitle.Trim();
                    task.Description = EditDescription?.Trim();
                    task.Priority = EditPriority;
                    task.Deadline = EditDeadline;
                    task.CategoryId = resolvedCategoryId;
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
                    Status = TodoStatus.Planned,
                    Deadline = EditDeadline,
                    CategoryId = resolvedCategoryId,
                    CreatedAt = DateTime.Now
                });
                db.SaveChanges();
            }

            LoadData();
            PrepareNewTask();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при сохранении задачи в базу данных:\n{ex.Message}",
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
            MessageBox.Show($"Ошибка при удалении задачи:\n{ex.Message}",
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

    // --- Управление категориями (с сохранением в SQLite) ---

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

                if (SelectedFilterCategory?.Id == cat.Id)
                    CurrentHeader = cat.Name;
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
}