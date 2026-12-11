using System;

namespace AtmLibrary
{
    public class Account
    {
        private string _pinCode;

        public string CardNumber { get; }
        public string OwnerFullName { get; set; }
        public string Email { get; set; }
        public decimal Balance { get; private set; }

        public Account(string cardNumber, string pinCode, string ownerFullName, decimal initialBalance, string email = "")
        {
            if (string.IsNullOrWhiteSpace(cardNumber))
                throw new ArgumentException("Номер картки не може бути порожнім.", nameof(cardNumber));
            if (string.IsNullOrWhiteSpace(pinCode))
                throw new ArgumentException("PIN-код не може бути порожнім.", nameof(pinCode));
            if (initialBalance < 0)
                throw new ArgumentOutOfRangeException(nameof(initialBalance), "Початковий баланс не може бути від'ємним.");

            CardNumber = NormalizeCardNumber(cardNumber);
            _pinCode = pinCode;
            OwnerFullName = ownerFullName;
            Balance = initialBalance;
            Email = email;
        }

        public static string NormalizeCardNumber(string cardNumber)
        {
            return cardNumber.Replace(" ", "").Replace("-", "").Trim();
        }

        public bool VerifyPin(string pinCode)
        {
            return string.Equals(_pinCode, pinCode, StringComparison.Ordinal);
        }

        public bool TryWithdraw(decimal amount)
        {
            if (amount <= 0 || amount > Balance)
                return false;

            Balance -= amount;
            return true;
        }

        public bool TryDeposit(decimal amount)
        {
            if (amount <= 0)
                return false;

            Balance += amount;
            return true;
        }

        public string GetFormattedCardNumber()
        {
            if (CardNumber.Length == 16)
            {
                return $"{CardNumber[..4]}-{CardNumber[4..8]}-{CardNumber[8..12]}-{CardNumber[12..16]}";
            }

            return CardNumber;
        }

        public override string ToString()
        {
            return $"{OwnerFullName} ({GetFormattedCardNumber()}) — Баланс: {Balance:N2} грн";
        }
    }
}
