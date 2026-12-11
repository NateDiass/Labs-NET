using System;
using System.Globalization;
using System.Text;
using AtmLibrary;

namespace AtmConsole
{
    internal class Program
    {
        private static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            Bank bank = Bank.CreateDemoBank();
            AutomatedTellerMachine atm = bank.Atms[0];

            // Підписка власних обробників подій для консольного додатку
            atm.AuthenticationCompleted += OnAtmNotification;
            atm.BalanceChecked += OnAtmNotification;
            atm.CashWithdrawn += OnAtmNotification;
            atm.CashDeposited += OnAtmNotification;
            atm.FundsTransferred += OnAtmNotification;

            Console.WriteLine("================================================");
            Console.WriteLine($"   {bank.Name} — Консольний банкомат ({atm.Id})");
            Console.WriteLine($"   Адреса: {atm.Address}");
            Console.WriteLine("================================================");
            Console.WriteLine("Тестові картки:");
            foreach (var acc in bank.Accounts)
            {
                Console.WriteLine($"  * {acc.GetFormattedCardNumber()} | {acc.OwnerFullName} | Баланс: {acc.Balance:N2} грн");
            }
            Console.WriteLine("  (PIN-коди відповідно: 1234, 4321, 0000)\n");

            bool running = true;
            while (running)
            {
                if (!atm.IsAuthenticated)
                {
                    Console.WriteLine("--- ВХІД У СИСТЕМУ БАНКОМАТУ ---");
                    Console.Write("Введіть номер картки (або '0' для виходу): ");
                    string? card = Console.ReadLine()?.Trim();
                    if (string.IsNullOrEmpty(card) || card == "0")
                    {
                        running = false;
                        continue;
                    }

                    Console.Write("Введіть PIN-код: ");
                    string pin = Console.ReadLine()?.Trim() ?? "";
                    atm.Authenticate(card, pin);
                    Console.WriteLine();
                    continue;
                }

                Console.WriteLine("------------------------------------------------");
                Console.WriteLine($"Клієнт: {atm.CurrentAccount!.OwnerFullName} | Готівка в банкоматі: {atm.CashAvailable:N2} грн");
                Console.WriteLine("1. Перегляд балансу");
                Console.WriteLine("2. Зняття коштів");
                Console.WriteLine("3. Зарахування коштів на картку");
                Console.WriteLine("4. Перерахування коштів на іншу картку");
                Console.WriteLine("5. Забрати картку (вийти з акаунту)");
                Console.WriteLine("0. Завершити роботу");
                Console.Write("Оберіть операцію: ");

                string? choice = Console.ReadLine()?.Trim();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        atm.CheckBalance();
                        break;

                    case "2":
                        if (TryReadAmount("Введіть суму для зняття (грн): ", out decimal withdrawAmount))
                            atm.Withdraw(withdrawAmount);
                        break;

                    case "3":
                        if (TryReadAmount("Введіть суму для зарахування (грн): ", out decimal depositAmount))
                            atm.Deposit(depositAmount);
                        break;

                    case "4":
                        Console.Write("Введіть номер картки отримувача: ");
                        string targetCard = Console.ReadLine()?.Trim() ?? "";
                        if (TryReadAmount("Введіть суму переказу (грн): ", out decimal transferAmount))
                            atm.Transfer(targetCard, transferAmount);
                        break;

                    case "5":
                        atm.Logout();
                        Console.WriteLine("Картку повернено. Дякуємо за користування банкоматом!");
                        break;

                    case "0":
                        running = false;
                        break;

                    default:
                        Console.WriteLine("Невідома команда. Спробуйте ще раз.");
                        break;
                }

                Console.WriteLine();
            }

            Console.WriteLine("Роботу консольного банкомату завершено.");
        }

        private static void OnAtmNotification(object sender, AtmEventArgs e)
        {
            string status = e.IsSuccess ? "УСПІХ" : "ПОМИЛКА";
            Console.WriteLine($"[{e.Timestamp:HH:mm:ss}] [{status}] {e.Message}");
        }

        private static bool TryReadAmount(string prompt, out decimal amount)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim().Replace(',', '.');
            if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out amount))
            {
                return true;
            }

            Console.WriteLine("Помилка: некоректний формат суми.");
            return false;
        }
    }
}
