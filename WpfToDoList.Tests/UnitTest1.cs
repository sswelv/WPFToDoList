using System;
using System.Drawing;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using WpfToDoList.Converters;
using WpfToDoList.Models;
using Xunit;
using Color = System.Windows.Media.Color;

namespace WpfToDoList.Tests;

public class TodoAppTests
{
    // 1. Проверка вычисляемого свойства IsCompleted
    [Theory]
    [InlineData(TodoStatus.Completed, true)]
    [InlineData(TodoStatus.Planned, false)]
    [InlineData(TodoStatus.InProgress, false)]
    [InlineData(TodoStatus.Cancelled, false)]
    public void TaskItem_IsCompleted_ReturnsCorrectValue(TodoStatus status, bool expected)
    {
        var task = new TaskItem { Title = "Тестовая задача", Status = status };

        Assert.Equal(expected, task.IsCompleted);
    }

    // 2. Проверка значений по умолчанию у новой категории
    [Fact]
    public void Category_DefaultValues_AreInitializedCorrectly()
    {
        var category = new Category { Name = "Учёба" };

        Assert.Equal("#3B82F6", category.ColorHex);
        Assert.NotNull(category.Tasks);
        Assert.Empty(category.Tasks);
    }

    // 3. Проверка перевода приоритетов и статусов на русский язык
    [Theory]
    [InlineData(TaskPriority.Low, "Низкий")]
    [InlineData(TaskPriority.Medium, "Средний")]
    [InlineData(TaskPriority.High, "Высокий")]
    [InlineData(TodoStatus.Planned, "Запланирована")]
    [InlineData(TodoStatus.Completed, "Завершена")]
    public void EnumToRussianConverter_TranslatesCorrectly(object input, string expected)
    {
        var converter = new EnumToRussianConverter();

        var result = converter.Convert(input, typeof(string), null!, CultureInfo.CurrentCulture);

        Assert.Equal(expected, result);
    }

    // 4. Проверка подсветки просроченной задачи (должен быть светло-красный фон)
    [Fact]
    public void DeadlineToBrushConverter_OverdueTask_ReturnsRedTint()
    {
        var converter = new DeadlineToBrushConverter();
        var overdueTask = new TaskItem
        {
            Title = "Сдать курсовую",
            Status = TodoStatus.Planned,
            Deadline = DateTime.Now.AddDays(-1)
        };

        var brush = converter.Convert(overdueTask, typeof(Brush), null!, CultureInfo.CurrentCulture) as SolidColorBrush;

        Assert.NotNull(brush);
        Assert.Equal(Color.FromRgb(254, 242, 242), brush!.Color);
    }

    // 5. Проверка подсветки срочной задачи (меньше 24 часов -> светло-жёлтый фон)
    [Fact]
    public void DeadlineToBrushConverter_DueWithin24Hours_ReturnsYellowTint()
    {
        var converter = new DeadlineToBrushConverter();
        var urgentTask = new TaskItem
        {
            Title = "Подготовить презентацию",
            Status = TodoStatus.Planned,
            Deadline = DateTime.Now.AddHours(5)
        };

        var brush = converter.Convert(urgentTask, typeof(Brush), null!, CultureInfo.CurrentCulture) as SolidColorBrush;

        Assert.NotNull(brush);
        Assert.Equal(Color.FromRgb(254, 252, 232), brush!.Color);
    }

    // 6. Проверка, что выполненная просроченная задача НЕ подсвечивается красным
    [Fact]
    public void DeadlineToBrushConverter_CompletedOverdueTask_ReturnsWhite()
    {
        var converter = new DeadlineToBrushConverter();
        var completedTask = new TaskItem
        {
            Title = "Старая выполненная задача",
            Status = TodoStatus.Completed,
            Deadline = DateTime.Now.AddDays(-5)
        };

        var brush = converter.Convert(completedTask, typeof(Brush), null!, CultureInfo.CurrentCulture);

        Assert.Equal(Brushes.White, brush);
    }

    // 7. Проверка скрытия пустых полей в карточке задачи
    [Theory]
    [InlineData(null, Visibility.Collapsed)]
    [InlineData("", Visibility.Collapsed)]
    [InlineData("   ", Visibility.Collapsed)]
    [InlineData("Описание задачи", Visibility.Visible)]
    public void NullOrEmptyToVisibilityConverter_ReturnsExpectedVisibility(string? input, Visibility expected)
    {
        var converter = new NullOrEmptyToVisibilityConverter();

        var result = converter.Convert(input!, typeof(Visibility), null!, CultureInfo.CurrentCulture);

        Assert.Equal(expected, result);
    }
}