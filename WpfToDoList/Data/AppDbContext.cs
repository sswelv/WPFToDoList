using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using global::WpfToDoList.Models;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace WpfToDoList.Data; // база данных

public class AppDbContext : DbContext
{
    public static string DbPath => Path.Combine(AppContext.BaseDirectory, "todolist.db");

    public DbSet<TaskItem> Tasks => Set<TaskItem>(); 
    public DbSet<Category> Categories => Set<Category>();

    public AppDbContext ()
    {

    }

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite($"Data Source={DbPath}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>()
            .Property(c => c.Id)
            .ValueGeneratedOnAdd();

        modelBuilder.Entity<TaskItem>()
            .Property(t => t.Id)
            .ValueGeneratedOnAdd();

        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.Category)
            .WithMany(c => c.Tasks)
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        // Начальные категории при первом создании БД
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Учебные проекты", ColorHex = "#3B82F6" },
            new Category { Id = 2, Name = "Домашние дела", ColorHex = "#22C55E" },
            new Category { Id = 3, Name = "Спорт", ColorHex = "#F97316" },
            new Category { Id = 4, Name = "Работа", ColorHex = "#8B5CF6" }
        );
    }
}