using System;

namespace AtmLibrary
{
    public enum AtmOperationType
    {
        Authentication,
        BalanceCheck,
        Withdrawal,
        Deposit,
        Transfer
    }

    public class AtmEventArgs : EventArgs
    {
        public AtmOperationType OperationType { get; }
        public bool IsSuccess { get; }
        public string Message { get; }
        public string? CardNumber { get; }
        public decimal Amount { get; }
        public DateTime Timestamp { get; }

        public AtmEventArgs(
            AtmOperationType operationType,
            bool isSuccess,
            string message,
            string? cardNumber = null,
            decimal amount = 0m)
        {
            OperationType = operationType;
            IsSuccess = isSuccess;
            Message = message;
            CardNumber = cardNumber;
            Amount = amount;
            Timestamp = DateTime.Now;
        }
    }

    public delegate void AtmOperationHandler(object sender, AtmEventArgs e);
}
