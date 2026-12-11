using System;
using System.Collections.Generic;
using System.Linq;

namespace AtmLibrary
{
    public class Bank
    {
        public string Name { get; }
        public List<AutomatedTellerMachine> Atms { get; } = new();
        public List<Account> Accounts { get; } = new();

        public Bank(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Назва банку не може бути порожньою.", nameof(name));

            Name = name;
        }

        public void AddAccount(Account account)
        {
            Accounts.Add(account);
        }

        public void AddAtm(AutomatedTellerMachine atm)
        {
            Atms.Add(atm);
        }

        public Account? FindAccount(string cardNumber)
        {
            if (string.IsNullOrWhiteSpace(cardNumber))
                return null;

            string normalized = Account.NormalizeCardNumber(cardNumber);
            return Accounts.FirstOrDefault(a =>
                string.Equals(a.CardNumber, normalized, StringComparison.Ordinal));
        }

        public AutomatedTellerMachine? FindAtm(string atmId)
        {
            return Atms.FirstOrDefault(a =>
                string.Equals(a.Id, atmId, StringComparison.OrdinalIgnoreCase));
        }

        public static Bank CreateDemoBank()
        {
            var bank = new Bank("ПолітехБанк");

            bank.AddAccount(new Account("4149-1111-2222-3333", "1234", "Горай Максим Андрійович", 15000.00m, "horai@example.com"));
            bank.AddAccount(new Account("4149-4444-5555-6666", "4321", "Іваненко Олександр Петрович", 8500.50m, "ivanenko@example.com"));
            bank.AddAccount(new Account("4149-7777-8888-9999", "0000", "Коваленко Марія Сергіївна", 25400.00m, "kovalenko@example.com"));

            bank.AddAtm(new AutomatedTellerMachine("ATM-01", "вул. Чуднівська, 103 (ЖДТУ)", 50000.00m, bank));
            bank.AddAtm(new AutomatedTellerMachine("ATM-02", "вул. Київська, 77 (ТРЦ Глобал)", 120000.00m, bank));

            return bank;
        }
    }
}
