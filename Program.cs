using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;

namespace ShopInventoryApp
{
    class Program
    {
        private const string ConnectionString = "Data Source=shop.db;";

        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            InitializeDatabase();

            bool running = true;
            while (running)
            {
                Console.WriteLine("\n=== Система учёта товаров ===");
                Console.WriteLine("1 — Добавить категорию");
                Console.WriteLine("2 — Добавить товар");
                Console.WriteLine("3 — Показать товары");
                Console.WriteLine("4 — Удалить товар (мягкое удаление)");
                Console.WriteLine("0 — Выход");
                Console.Write("\nВыберите команду: ");

                string? input = Console.ReadLine();

                switch (input)
                {
                    case "1":
                        AddCategory();
                        break;
                    case "2":
                        AddProduct();
                        break;
                    case "3":
                        ShowProducts();
                        break;
                    case "4":
                        DeleteProduct();
                        break;
                    case "0":
                        running = false;
                        Console.WriteLine("До свидания!");
                        break;
                    default:
                        Console.WriteLine("Неверная команда. Попробуйте снова.");
                        break;
                }
            }
        }

        static void InitializeDatabase()
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();

            var commands = new[]
            {
                @"CREATE TABLE IF NOT EXISTS Category (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL UNIQUE
                );",

                @"CREATE TABLE IF NOT EXISTS Product (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Price REAL NOT NULL CHECK(Price >= 0),
                    CategoryId INTEGER NOT NULL,
                    IsDeleted INTEGER NOT NULL DEFAULT 0 CHECK(IsDeleted IN (0, 1)),
                    FOREIGN KEY(CategoryId) REFERENCES Category(Id)
                );"
            };

            foreach (var cmdText in commands)
            {
                using var command = new SqliteCommand(cmdText, connection);
                command.ExecuteNonQuery();
            }
        }

        static void AddCategory()
        {
            Console.Write("Введите название категории: ");
            string? name = Console.ReadLine()?.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                Console.WriteLine("Название не может быть пустым.");
                return;
            }

            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();

            try
            {
                using var command = new SqliteCommand(
                    "INSERT INTO Category (Name) VALUES (@Name);",
                    connection);
                command.Parameters.AddWithValue("@Name", name);
                command.ExecuteNonQuery();

                Console.WriteLine($"Категория '{name}' успешно добавлена.");
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                Console.WriteLine($"Категория с названием '{name}' уже существует.");
            }
        }

        static void AddProduct()
        {
            Console.Write("Введите название товара: ");
            string? name = Console.ReadLine()?.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                Console.WriteLine("Название товара не может быть пустым.");
                return;
            }

            Console.Write("Введите цену товара: ");
            if (!double.TryParse(Console.ReadLine(), out double price) || price < 0)
            {
                Console.WriteLine("Некорректная цена.");
                return;
            }

            Console.Write("Введите ID категории: ");
            if (!int.TryParse(Console.ReadLine(), out int categoryId))
            {
                Console.WriteLine("Некорректный ID категории.");
                return;
            }

            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();

            using (var checkCmd = new SqliteCommand("SELECT COUNT(*) FROM Category WHERE Id = @Id;", connection))
            {
                checkCmd.Parameters.AddWithValue("@Id", categoryId);
                long count = (long)checkCmd.ExecuteScalar()!;
                if (count == 0)
                {
                    Console.WriteLine($"Категория с ID {categoryId} не существует.");
                    return;
                }
            }

            using var insertCmd = new SqliteCommand(
                "INSERT INTO Product (Name, Price, CategoryId, IsDeleted) VALUES (@Name, @Price, @CategoryId, 0);",
                connection);
            insertCmd.Parameters.AddWithValue("@Name", name);
            insertCmd.Parameters.AddWithValue("@Price", price);
            insertCmd.Parameters.AddWithValue("@CategoryId", categoryId);

            insertCmd.ExecuteNonQuery();
            Console.WriteLine($"Товар '{name}' успешно добавлен.");
        }

        static void ShowProducts()
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();

            using var command = new SqliteCommand(
                @"SELECT p.Id, p.Name, p.Price, c.Name AS CategoryName
                  FROM Product p
                  JOIN Category c ON p.CategoryId = c.Id
                  WHERE p.IsDeleted = 0
                  ORDER BY p.Id;", connection);

            using var reader = command.ExecuteReader();

            Console.WriteLine("\nСписок товаров:");
            Console.WriteLine("ID   | Название              | Цена     | Категория");
            Console.WriteLine("-----|-----------------------|----------|------------------");

            bool hasRows = false;
            while (reader.Read())
            {
                hasRows = true;
                int id = reader.GetInt32(0);
                string name = reader.GetString(1);
                double price = reader.GetDouble(2);
                string category = reader.GetString(3);

                Console.WriteLine($"{id,-4} | {name,-20} | {price,8:F2} | {category}");
            }

            if (!hasRows)
            {
                Console.WriteLine("Нет активных товаров.");
            }
        }

        static void DeleteProduct()
        {
            Console.Write("Введите ID товара для удаления: ");
            if (!int.TryParse(Console.ReadLine(), out int productId))
            {
                Console.WriteLine("Некорректный ID.");
                return;
            }

            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();

            using (var checkCmd = new SqliteCommand(
                "SELECT COUNT(*) FROM Product WHERE Id = @Id AND IsDeleted = 0;", connection))
            {
                checkCmd.Parameters.AddWithValue("@Id", productId);
                long count = (long)checkCmd.ExecuteScalar()!;
                if (count == 0)
                {
                    Console.WriteLine($"Товар с ID {productId} не найден или уже удалён.");
                    return;
                }
            }

            using var updateCmd = new SqliteCommand(
                "UPDATE Product SET IsDeleted = 1 WHERE Id = @Id;", connection);
            updateCmd.Parameters.AddWithValue("@Id", productId);
            updateCmd.ExecuteNonQuery();

            Console.WriteLine($"Товар с ID {productId} помечен как удалённый.");
        }
    }
}