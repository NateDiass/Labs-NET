using System;

namespace AtmLibrary
{
    public class AutomatedTellerMachine
    {
        private readonly Bank _bank;

        public string Id { get; }
        public string Address { get; set; }
        public decimal CashAvailable { get; private set; }
        public Account? CurrentAccount { get; private set; }
        public bool IsAuthenticated => CurrentAccount != null;

        public event AtmOperationHandler? AuthenticationCompleted;
        public event AtmOperationHandler? BalanceChecked;
        public event AtmOperationHandler? CashWithdrawn;
        public event AtmOperationHandler? CashDeposited;
        public event AtmOperationHandler? FundsTransferred;

        public AutomatedTellerMachine(string id, string address, decimal cashAvailable, Bank bank)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Ідентифікатор банкомату не може бути порожнім.", nameof(id));
            if (cashAvailable < 0)
                throw new ArgumentOutOfRangeException(nameof(cashAvailable));

            Id = id;
            Address = address;
            CashAvailable = cashAvailable;
            _bank = bank ?? throw new ArgumentNullException(nameof(bank));
        }

        public bool Authenticate(string cardNumber, string pinCode)
        {
            var account = _bank.FindAccount(cardNumber);
            if (account == null)
            {
                CurrentAccount = null;
                AuthenticationCompleted?.Invoke(this, new AtmEventArgs(
                    AtmOperationType.Authentication,
                    false,
                    $"Помилка аутентифікації: картку '{cardNumber}' не знайдено.",
                    cardNumber));
                return false;
            }

            if (!account.VerifyPin(pinCode))
            {
                CurrentAccount = null;
                AuthenticationCompleted?.Invoke(this, new AtmEventArgs(
                    AtmOperationType.Authentication,
                    false,
                    "Помилка аутентифікації: невірний PIN-код.",
                    account.GetFormattedCardNumber()));
                return false;
            }

            CurrentAccount = account;
            AuthenticationCompleted?.Invoke(this, new AtmEventArgs(
                AtmOperationType.Authentication,
                true,
                $"Аутентифікація успішна! Вітаємо, {account.OwnerFullName}.",
                account.GetFormattedCardNumber()));
            return true;
        }

        public void Logout()
        {
            CurrentAccount = null;
        }

        public decimal? CheckBalance()
        {
            if (CurrentAccount == null)
            {
                BalanceChecked?.Invoke(this, new AtmEventArgs(
                    AtmOperationType.BalanceCheck,
                    false,
                    "Операція відхилена: спочатку виконайте аутентифікацію."));
                return null;
            }

            BalanceChecked?.Invoke(this, new AtmEventArgs(
                AtmOperationType.BalanceCheck,
                true,
                $"Поточний баланс картки {CurrentAccount.GetFormattedCardNumber()}: {CurrentAccount.Balance:N2} грн.",
                CurrentAccount.GetFormattedCardNumber(),
                CurrentAccount.Balance));

            return CurrentAccount.Balance;
        }

        public bool Withdraw(decimal amount)
        {
            if (CurrentAccount == null)
            {
                CashWithdrawn?.Invoke(this, new AtmEventArgs(
                    AtmOperationType.Withdrawal,
                    false,
                    "Операція відхилена: спочатку виконайте аутентифікацію."));
                return false;
            }

            if (amount <= 0)
            {
                CashWithdrawn?.Invoke(this, new AtmEventArgs(
                    AtmOperationType.Withdrawal,
                    false,
                    "Сума зняття повинна бути більшою за 0.",
                    CurrentAccount.GetFormattedCardNumber(),
                    amount));
                return false;
            }

            if (amount > CashAvailable)
            {
                CashWithdrawn?.Invoke(this, new AtmEventArgs(
                    AtmOperationType.Withdrawal,
                    false,
                    $"У банкоматі {Id} недостатньо готівки (доступно: {CashAvailable:N2} грн).",
                    CurrentAccount.GetFormattedCardNumber(),
                    amount));
                return false;
            }

            if (!CurrentAccount.TryWithdraw(amount))
            {
                CashWithdrawn?.Invoke(this, new AtmEventArgs(
                    AtmOperationType.Withdrawal,
                    false,
                    $"Недостатньо коштів на рахунку. Ваш баланс: {CurrentAccount.Balance:N2} грн.",
                    CurrentAccount.GetFormattedCardNumber(),
                    amount));
                return false;
            }

            CashAvailable -= amount;
            CashWithdrawn?.Invoke(this, new AtmEventArgs(
                AtmOperationType.Withdrawal,
                true,
                $"Успішно знято {amount:N2} грн. Залишок на рахунку: {CurrentAccount.Balance:N2} грн.",
                CurrentAccount.GetFormattedCardNumber(),
                amount));
            return true;
        }

        public bool Deposit(decimal amount)
        {
            if (CurrentAccount == null)
            {
                CashDeposited?.Invoke(this, new AtmEventArgs(
                    AtmOperationType.Deposit,
                    false,
                    "Операція відхилена: спочатку виконайте аутентифікацію."));
                return false;
            }

            if (amount <= 0)
            {
                CashDeposited?.Invoke(this, new AtmEventArgs(
                    AtmOperationType.Deposit,
                    false,
                    "Сума зарахування повинна бути більшою за 0.",
                    CurrentAccount.GetFormattedCardNumber(),
                    amount));
                return false;
            }

            CurrentAccount.TryDeposit(amount);
            CashAvailable += amount;

            CashDeposited?.Invoke(this, new AtmEventArgs(
                AtmOperationType.Deposit,
                true,
                $"На картку зараховано {amount:N2} грн. Новий баланс: {CurrentAccount.Balance:N2} грн.",
                CurrentAccount.GetFormattedCardNumber(),
                amount));
            return true;
        }

        public bool Transfer(string targetCardNumber, decimal amount)
        {
            if (CurrentAccount == null)
            {
                FundsTransferred?.Invoke(this, new AtmEventArgs(
                    AtmOperationType.Transfer,
                    false,
                    "Операція відхилена: спочатку виконайте аутентифікацію."));
                return false;
            }

            if (amount <= 0)
            {
                FundsTransferred?.Invoke(this, new AtmEventArgs(
                    AtmOperationType.Transfer,
                    false,
                    "Сума переказу повинна бути більшою за 0.",
                    CurrentAccount.GetFormattedCardNumber(),
                    amount));
                return false;
            }

            var targetAccount = _bank.FindAccount(targetCardNumber);
            if (targetAccount == null)
            {
                FundsTransferred?.Invoke(this, new AtmEventArgs(
                    AtmOperationType.Transfer,
                    false,
                    $"Картку отримувача '{targetCardNumber}' не знайдено.",
                    CurrentAccount.GetFormattedCardNumber(),
                    amount));
                return false;
            }

            if (string.Equals(targetAccount.CardNumber, CurrentAccount.CardNumber, StringComparison.Ordinal))
            {
                FundsTransferred?.Invoke(this, new AtmEventArgs(
                    AtmOperationType.Transfer,
                    false,
                    "Неможливо переказати кошти на ту саму картку.",
                    CurrentAccount.GetFormattedCardNumber(),
                    amount));
                return false;
            }

            if (!CurrentAccount.TryWithdraw(amount))
            {
                FundsTransferred?.Invoke(this, new AtmEventArgs(
                    AtmOperationType.Transfer,
                    false,
                    $"Недостатньо коштів для переказу. Ваш баланс: {CurrentAccount.Balance:N2} грн.",
                    CurrentAccount.GetFormattedCardNumber(),
                    amount));
                return false;
            }

            targetAccount.TryDeposit(amount);
            FundsTransferred?.Invoke(this, new AtmEventArgs(
                AtmOperationType.Transfer,
                true,
                $"Переказано {amount:N2} грн на картку {targetAccount.GetFormattedCardNumber()} ({targetAccount.OwnerFullName}). Залишок: {CurrentAccount.Balance:N2} грн.",
                CurrentAccount.GetFormattedCardNumber(),
                amount));
            return true;
        }

        public override string ToString()
        {
            return $"{Id} — {Address} (Готівка: {CashAvailable:N2} грн)";
        }
    }
}
