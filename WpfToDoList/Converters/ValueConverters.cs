using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using WpfToDoList.Models;

namespace WpfToDoList.Converters;

// Мягкая подсветка фона карточки: просрочено -> светло-красный, < 24 ч -> светло-жёлтый
public class DeadlineToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is TaskItem task && task.Deadline.HasValue &&
            task.Status != TodoStatus.Completed && task.Status != TodoStatus.Cancelled)
        {
            var now = DateTime.Now;
            if (task.Deadline.Value < now)
                return new SolidColorBrush(Color.FromRgb(254, 242, 242)); // #FEF2F2

            if ((task.Deadline.Value - now).TotalHours <= 24)
                return new SolidColorBrush(Color.FromRgb(254, 252, 232)); // #FEFCE8
        }
        return Brushes.White;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

// Цвет рамки карточки для просроченных и срочных задач
public class DeadlineToBorderBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is TaskItem task && task.Deadline.HasValue &&
            task.Status != TodoStatus.Completed && task.Status != TodoStatus.Cancelled)
        {
            var now = DateTime.Now;
            if (task.Deadline.Value < now)
                return new SolidColorBrush(Color.FromRgb(252, 165, 165)); // #FCA5A5

            if ((task.Deadline.Value - now).TotalHours <= 24)
                return new SolidColorBrush(Color.FromRgb(253, 224, 71)); // #FDE047
        }
        return new SolidColorBrush(Color.FromRgb(229, 231, 235)); // #E5E7EB
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

// Цвет из HEX-строки (внутренний, пользователю HEX не показывается)
public class HexToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string hex && !string.IsNullOrWhiteSpace(hex))
        {
            try
            {
                return (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
            }
            catch { }
        }
        return new SolidColorBrush(Color.FromRgb(148, 163, 184));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

// Цвет бейджа приоритета
public class PriorityToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            TaskPriority.High => new SolidColorBrush(Color.FromRgb(220, 38, 38)),    // Красный
            TaskPriority.Medium => new SolidColorBrush(Color.FromRgb(217, 119, 6)),  // Янтарный
            TaskPriority.Low => new SolidColorBrush(Color.FromRgb(22, 163, 74)),     // Зелёный
            _ => Brushes.Gray
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

// Русские названия статусов и приоритетов
public class EnumToRussianConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            TaskPriority.Low => "Низкий",
            TaskPriority.Medium => "Средний",
            TaskPriority.High => "Высокий",
            TodoStatus.Planned => "Запланирована",
            TodoStatus.InProgress => "В процессе",
            TodoStatus.Completed => "Завершена",
            TodoStatus.Cancelled => "Отменена",
            _ => value?.ToString() ?? string.Empty
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

// Скрытие пустых значений (например, если нет описания или дедлайна)
public class NullOrEmptyToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value == null) return Visibility.Collapsed;
        if (value is string s && string.IsNullOrWhiteSpace(s)) return Visibility.Collapsed;
        return Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}