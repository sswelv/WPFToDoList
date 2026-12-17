using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using global::WpfToDoList.Models;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace WpfToDoList.Data;

public class AppDbContext : DbContext
{
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Category> Categories => Set<Category>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "todolist.db");
        optionsBuilder.UseSqlite($"Data Source={dbPath}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.Category)
            .WithMany(c => c.Tasks)
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        // Системный справочник категорий по умолчанию
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Учебные проекты", ColorHex = "#3F51B5" },
            new Category { Id = 2, Name = "Домашние дела", ColorHex = "#4CAF50" },
            new Category { Id = 3, Name = "Спорт", ColorHex = "#FF9800" },
            new Category { Id = 4, Name = "Работа", ColorHex = "#9C27B0" }
        );
    }
}
