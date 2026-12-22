using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DeliveryApp
{
    public abstract class DeliveryMethod : IComparable<DeliveryMethod>
    {
        private string _name = string.Empty;
        private double _ratePerKg;

        public string Name
        {
            get => _name;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("Назва способу доставки не може бути порожньою.", nameof(value));
                }

                _name = value.Trim();
            }
        }

        public double RatePerKg
        {
            get => _ratePerKg;
            set
            {
                if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(value),
                        "Ставка за кг має бути скінченним невід'ємним числом.");
                }

                _ratePerKg = value;
            }
        }

        /// <summary>
        /// Вартість доставки для контрольної ваги 1 кг — використовується для природного сортування.
        /// </summary>
        public double ReferenceCost => CalculateCost(1.0);

        protected DeliveryMethod(string name, double ratePerKg)
        {
            Name = name;
            RatePerKg = ratePerKg;
        }

        public abstract double CalculateCost(double weightKg);

        protected static void ValidateWeight(double weightKg)
        {
            if (double.IsNaN(weightKg) || double.IsInfinity(weightKg) || weightKg < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(weightKg),
                    "Вага посилки не може бути від'ємною, NaN або нескінченністю.");
            }
        }

        public int CompareTo(DeliveryMethod? other)
        {
            if (other is null)
            {
                return 1;
            }

            int costComparison = ReferenceCost.CompareTo(other.ReferenceCost);
            if (costComparison != 0)
            {
                return costComparison;
            }

            return string.Compare(Name, other.Name, StringComparison.CurrentCultureIgnoreCase);
        }

        public abstract override string ToString();
    }

    public class StandardDelivery : DeliveryMethod
    {
        public StandardDelivery(string name, double ratePerKg)
            : base(name, ratePerKg)
        {
        }

        public override double CalculateCost(double weightKg)
        {
            ValidateWeight(weightKg);
            return weightKg * RatePerKg;
        }

        public override string ToString()
        {
            return $"[Стандартна] {Name} | Ставка: {RatePerKg:F2} грн/кг | За 1 кг: {ReferenceCost:F2} грн";
        }
    }

    public class ExpressDelivery : DeliveryMethod
    {
        private double _speedMultiplier;
        private double _surcharge;

        public double SpeedMultiplier
        {
            get => _speedMultiplier;
            set
            {
                if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(value),
                        "Коефіцієнт швидкості має бути скінченним додатним числом (більше 0).");
                }

                _speedMultiplier = value;
            }
        }

        public double Surcharge
        {
            get => _surcharge;
            set
            {
                if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(value),
                        "Надбавка не може бути від'ємною, NaN або нескінченністю.");
                }

                _surcharge = value;
            }
        }

        public ExpressDelivery(string name, double ratePerKg, double speedMultiplier, double surcharge)
            : base(name, ratePerKg)
        {
            SpeedMultiplier = speedMultiplier;
            Surcharge = surcharge;
        }

        public override double CalculateCost(double weightKg)
        {
            ValidateWeight(weightKg);
            return weightKg * RatePerKg * SpeedMultiplier + Surcharge;
        }

        public override string ToString()
        {
            return $"[Експрес] {Name} | Ставка: {RatePerKg:F2} грн/кг | " +
                   $"Коеф. швидкості: x{SpeedMultiplier:F2} | Надбавка: {Surcharge:F2} грн | " +
                   $"За 1 кг: {ReferenceCost:F2} грн";
        }
    }

    internal class Program
    {
        private static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            var methods = new List<DeliveryMethod>();
            bool running = true;

            while (running)
            {
                PrintMenu();
                int choice = ReadIntInRange("Оберіть пункт меню: ", 0, 4);
                Console.WriteLine();

                switch (choice)
                {
                    case 1:
                        AddDeliveryMethod(methods);
                        break;
                    case 2:
                        CalculateDeliveryCost(methods);
                        break;
                    case 3:
                        ShowAllMethods(methods);
                        break;
                    case 4:
                        SortMethods(methods);
                        break;
                    case 0:
                        running = false;
                        Console.WriteLine("Роботу завершено.");
                        break;
                }

                Console.WriteLine();
            }
        }

        private static void PrintMenu()
        {
            Console.WriteLine("=== Довідник способів доставки ===");
            Console.WriteLine("1. Додати спосіб доставки");
            Console.WriteLine("2. Розрахувати вартість доставки");
            Console.WriteLine("3. Показати всі способи доставки");
            Console.WriteLine("4. Відсортувати від найдешевшого до найдорожчого (за 1 кг)");
            Console.WriteLine("0. Вихід");
        }

        private static void AddDeliveryMethod(List<DeliveryMethod> methods)
        {
            Console.WriteLine("Оберіть тип доставки:");
            Console.WriteLine("1. Стандартна (без надбавок)");
            Console.WriteLine("2. Експрес (коефіцієнт швидкості + фіксована надбавка)");
            Console.WriteLine("0. Скасувати");

            int typeChoice = ReadIntInRange("Ваш вибір: ", 0, 2);
            if (typeChoice == 0)
            {
                return;
            }

            string name = ReadNonEmptyString("Введіть назву способу доставки: ");
            double ratePerKg = ReadDouble("Введіть ставку за 1 кг (грн, >= 0): ", 0.0, inclusive: true);

            try
            {
                if (typeChoice == 1)
                {
                    methods.Add(new StandardDelivery(name, ratePerKg));
                }
                else
                {
                    double speedMultiplier = ReadDouble(
                        "Введіть коефіцієнт швидкості (> 0, напр. 1.5): ",
                        0.0,
                        inclusive: false);
                    double surcharge = ReadDouble(
                        "Введіть фіксовану надбавку (грн, >= 0): ",
                        0.0,
                        inclusive: true);

                    methods.Add(new ExpressDelivery(name, ratePerKg, speedMultiplier, surcharge));
                }

                Console.WriteLine("Спосіб доставки успішно додано.");
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"Помилка створення запису: {ex.Message}");
            }
        }

        private static void CalculateDeliveryCost(List<DeliveryMethod> methods)
        {
            if (methods.Count == 0)
            {
                Console.WriteLine("Довідник порожній. Спочатку додайте хоча б один спосіб доставки.");
                return;
            }

            ShowAllMethods(methods);
            int index = ReadIntInRange("Оберіть номер способу доставки: ", 1, methods.Count) - 1;
            double weightKg = ReadDouble("Введіть вагу посилки в кг (>= 0): ", 0.0, inclusive: true);

            DeliveryMethod selected = methods[index];
            try
            {
                double cost = selected.CalculateCost(weightKg);
                Console.WriteLine($"Спосіб: {selected.Name}");
                Console.WriteLine($"Вага: {weightKg:F2} кг");
                Console.WriteLine($"Вартість доставки: {cost:F2} грн");
            }
            catch (ArgumentOutOfRangeException ex)
            {
                Console.WriteLine($"Помилка розрахунку: {ex.Message}");
            }
        }

        private static void ShowAllMethods(List<DeliveryMethod> methods)
        {
            if (methods.Count == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }

            Console.WriteLine("Список способів доставки:");
            for (int i = 0; i < methods.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {methods[i]}");
            }
        }

        private static void SortMethods(List<DeliveryMethod> methods)
        {
            if (methods.Count == 0)
            {
                Console.WriteLine("Довідник порожній — сортувати нічого.");
                return;
            }

            methods.Sort();
            Console.WriteLine("Відсортовано від найдешевшого до найдорожчого за контрольною вагою 1 кг:");
            ShowAllMethods(methods);
        }

        private static int ReadIntInRange(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();

                if (int.TryParse(input, out int value) && value >= min && value <= max)
                {
                    return value;
                }

                Console.WriteLine($"Помилка: введіть ціле число від {min} до {max}.");
            }
        }

        private static string ReadNonEmptyString(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();

                if (!string.IsNullOrWhiteSpace(input))
                {
                    return input;
                }

                Console.WriteLine("Помилка: рядок не може бути порожнім.");
            }
        }

        private static double ReadDouble(string prompt, double minValue, bool inclusive)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();

                if (string.IsNullOrWhiteSpace(input))
                {
                    Console.WriteLine("Помилка: поле не може бути порожнім.");
                    continue;
                }

                string normalized = input.Replace(',', '.');
                bool parsed = double.TryParse(
                    normalized,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double value);

                if (!parsed || double.IsNaN(value) || double.IsInfinity(value))
                {
                    Console.WriteLine("Помилка: введіть коректне число (наприклад, 12.5 або 12,5).");
                    continue;
                }

                bool inRange = inclusive ? value >= minValue : value > minValue;
                if (!inRange)
                {
                    string rule = inclusive ? $"не менше {minValue}" : $"строго більше {minValue}";
                    Console.WriteLine($"Помилка: значення має бути {rule}.");
                    continue;
                }

                return value == 0.0 ? 0.0 : value;
            }
        }
    }
}
