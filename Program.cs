using System;
using System.Collections.Generic;
using System.Globalization;

namespace Lab3_ExpenseTracker
{
    public interface IHasAmount
    {
        decimal Amount { get; }
    }

    public class Expense : IHasAmount
    {
        public string Category { get; }
        public string Shop { get; }
        public DateTime Date { get; }
        public decimal Amount { get; }

        public Expense(string category, string shop, decimal amount, DateTime? date = null)
        {
            if (string.IsNullOrWhiteSpace(category))
            {
                throw new ArgumentException("Категорія не може бути порожньою.", nameof(category));
            }

            if (string.IsNullOrWhiteSpace(shop))
            {
                throw new ArgumentException("Назва магазину не може бути порожньою.", nameof(shop));
            }

            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Сума витрати має бути додатною.");
            }

            Category = category.Trim();
            Shop = shop.Trim();
            Amount = amount;
            Date = date ?? DateTime.Today;
        }

        public override string ToString() =>
            $"{Date:yyyy-MM-dd} | {Category} | {Shop} | {Amount:F2} грн";
    }

    public class BudgetExceededEventArgs<T> : EventArgs where T : IHasAmount
    {
        public T Item { get; }
        public decimal TotalSpent { get; }
        public decimal Budget { get; }

        public BudgetExceededEventArgs(T item, decimal totalSpent, decimal budget)
        {
            Item = item;
            TotalSpent = totalSpent;
            Budget = budget;
        }
    }

    public class ExpenseLog<T> where T : class, IHasAmount
    {
        private readonly List<T> _items = new();
        private Func<T, string>? _grouping;

        public decimal Budget { get; }
        public string CurrentGroupingName { get; private set; } = "Без групування";
        public int Count => _items.Count;

        public event EventHandler<BudgetExceededEventArgs<T>>? BudgetExceeded;

        public ExpenseLog(decimal budget)
        {
            if (budget < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(budget), "Бюджет не може бути від'ємним.");
            }

            Budget = budget;
        }

        public void SetGrouping(Func<T, string>? grouping, string groupingName = "Без групування")
        {
            _grouping = grouping;
            CurrentGroupingName = grouping is null ? "Без групування" : groupingName;
        }

        public void Add(T item)
        {
            if (item is null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            _items.Add(item);
            decimal total = GetTotal();

            if (total > Budget)
            {
                OnBudgetExceeded(new BudgetExceededEventArgs<T>(item, total, Budget));
            }
        }

        public decimal GetTotal()
        {
            decimal sum = 0m;
            foreach (T item in _items)
            {
                sum += item.Amount;
            }

            return sum;
        }

        public Dictionary<string, decimal> GetReport()
        {
            var report = new Dictionary<string, decimal>();

            foreach (T item in _items)
            {
                string key = _grouping is null ? "Усього" : _grouping(item);
                if (report.TryGetValue(key, out decimal current))
                {
                    report[key] = current + item.Amount;
                }
                else
                {
                    report[key] = item.Amount;
                }
            }

            return report;
        }

        public void ForEach(Action<T> action)
        {
            if (action is null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            foreach (T item in _items)
            {
                action(item);
            }
        }

        protected virtual void OnBudgetExceeded(BudgetExceededEventArgs<T> e)
        {
            BudgetExceeded?.Invoke(this, e);
        }
    }

    internal class Program
    {
        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.InputEncoding = System.Text.Encoding.UTF8;

            // Початкові дані у коді (бюджет 2000 грн)
            var log = new ExpenseLog<Expense>(budget: 2000m);
            log.Add(new Expense("Їжа", "АТБ", 450m, new DateTime(2026, 11, 14)));
            log.Add(new Expense("Транспорт", "Укрзалізниця", 350m, new DateTime(2026, 12, 2)));

            var overBudgetItems = new List<Expense>();

            // Підписник 1 — іменований метод
            log.BudgetExceeded += OnBudgetExceededAlert;

            // Підписник 2 — лямбда-вираз (додає запис до списку покупок понад бюджет)
            log.BudgetExceeded += (_, e) => overBudgetItems.Add(e.Item);

            bool isRunning = true;

            while (isRunning)
            {
                Console.WriteLine($"\n=== Облік витрат (Варіант 4) | Бюджет: {log.Budget:F2} грн | Витрачено: {log.GetTotal():F2} грн ===");
                Console.WriteLine("1. Вихід");
                Console.WriteLine("2. Додати витрату");
                Console.WriteLine("3. Показати всі витрати");
                Console.WriteLine("4. Показати звіт за поточним групуванням");
                Console.WriteLine("5. Обрати групування");
                Console.WriteLine("6. Показати покупки понад бюджет");

                int choice = ReadInt("Оберіть пункт меню (1-6): ", 1, 6);

                isRunning = choice switch
                {
                    1 => false,
                    2 => HandleAddExpense(log),
                    3 => HandleShowAll(log),
                    4 => HandleShowReport(log),
                    5 => HandleChooseGrouping(log),
                    6 => HandleShowOverBudget(overBudgetItems),
                    _ => true
                };
            }

            Console.WriteLine("Роботу завершено.");
        }

        // Іменований обробник події
        private static void OnBudgetExceededAlert(object? sender, BudgetExceededEventArgs<Expense> e)
        {
            Console.WriteLine($"Увага! Витрачено {e.TotalSpent:F2} грн із бюджету {e.Budget:F2} грн (остання покупка: {e.Item.Category} — {e.Item.Shop}, {e.Item.Amount:F2} грн).");
        }

        private static bool HandleAddExpense(ExpenseLog<Expense> log)
        {
            Console.WriteLine("\n--- Додавання витрати ---");
            string category = ReadNonEmpty("Категорія: ");
            string shop = ReadNonEmpty("Магазин: ");
            decimal amount = ReadPositiveDecimal("Сума (грн): ");

            try
            {
                var expense = new Expense(category, shop, amount, DateTime.Today);
                log.Add(expense);
                Console.WriteLine($"Запис додано: {expense}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка додавання: {ex.Message}");
            }

            return true;
        }

        private static bool HandleShowAll(ExpenseLog<Expense> log)
        {
            Console.WriteLine("\n--- Усі витрати ---");
            if (log.Count == 0)
            {
                Console.WriteLine("Витрат ще немає.");
                return true;
            }

            int index = 1;
            log.ForEach(e => Console.WriteLine($"{index++}. {e}"));
            return true;
        }

        private static bool HandleShowReport(ExpenseLog<Expense> log)
        {
            Console.WriteLine($"\n--- Звіт ({log.CurrentGroupingName}) ---");
            Dictionary<string, decimal> report = log.GetReport();

            if (report.Count == 0)
            {
                Console.WriteLine("Немає даних для звіту.");
                return true;
            }

            foreach (var pair in report)
            {
                Console.WriteLine($"{pair.Key}: {pair.Value:F2} грн");
            }

            return true;
        }

        private static bool HandleChooseGrouping(ExpenseLog<Expense> log)
        {
            Console.WriteLine("\n--- Вибір групування ---");
            Console.WriteLine("1. Без групування");
            Console.WriteLine("2. За категорією");
            Console.WriteLine("3. За магазином");
            Console.WriteLine("4. За місяцем");

            int mode = ReadInt("Оберіть режим (1-4): ", 1, 4);

            switch (mode)
            {
                case 1:
                    log.SetGrouping(null, "Без групування");
                    break;
                case 2:
                    log.SetGrouping(e => e.Category, "За категорією");
                    break;
                case 3:
                    log.SetGrouping(e => e.Shop, "За магазином");
                    break;
                case 4:
                    log.SetGrouping(e => e.Date.ToString("yyyy-MM"), "За місяцем");
                    break;
            }

            Console.WriteLine($"Встановлено режим: {log.CurrentGroupingName}");
            return true;
        }

        private static bool HandleShowOverBudget(List<Expense> overBudgetItems)
        {
            Console.WriteLine("\n--- Покупки понад бюджет ---");
            if (overBudgetItems.Count == 0)
            {
                Console.WriteLine("Покупок, що перевищили бюджет, ще не зафіксовано.");
                return true;
            }

            for (int i = 0; i < overBudgetItems.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {overBudgetItems[i]}");
            }

            return true;
        }

        private static string ReadNonEmpty(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(input))
                {
                    return input.Trim();
                }

                Console.WriteLine("Поле не може бути порожнім.");
            }
        }

        private static decimal ReadPositiveDecimal(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(input))
                {
                    string normalized = input.Trim().Replace(',', '.');
                    if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value) && value > 0)
                    {
                        return value;
                    }
                }

                Console.WriteLine("Введіть коректне додатне число (наприклад, 250 або 120.50).");
            }
        }

        private static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();
                if (int.TryParse(input, out int value) && value >= min && value <= max)
                {
                    return value;
                }

                Console.WriteLine($"Введіть ціле число від {min} до {max}.");
            }
        }
    }
}