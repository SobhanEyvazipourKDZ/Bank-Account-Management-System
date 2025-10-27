using System;
using System.Collections.Generic;
using System.Linq;

namespace BankManagementSystem
{
    // Custom exceptions
    public class InsufficientFundsException : Exception
    {
        public InsufficientFundsException(string message) : base(message) { }
    }

    public class InvalidAccountOperationException : Exception
    {
        public InvalidAccountOperationException(string message) : base(message) { }
    }

    // Enums
    public enum AccountType
    {
        Savings,
        Checking,
        Business
    }

    public enum TransactionType
    {
        Deposit,
        Withdrawal,
        Transfer
    }

    // Records for transaction data
    public record TransactionRecord(DateTime Date, TransactionType Type, decimal Amount, string Description);

    // Interfaces
    public interface IInterestEarning
    {
        void CalculateInterest();
    }

    public interface ITransaction
    {
        void Deposit(decimal amount);
        void Withdraw(decimal amount);
        void Transfer(BankAccount toAccount, decimal amount);
    }

    // Base abstract class
    public abstract class BankAccount : ITransaction
    {
        private static int _accountNumberSeed = 1000000000;
        
        public string AccountNumber { get; }
        public string Owner { get; }
        public decimal Balance { get; protected set; }
        public AccountType Type { get; }
        public DateTime CreatedDate { get; }
        protected List<TransactionRecord> Transactions { get; }

        protected BankAccount(string owner, decimal initialBalance, AccountType type)
        {
            if (string.IsNullOrWhiteSpace(owner))
                throw new ArgumentException("Owner name cannot be empty");
            
            if (initialBalance < 0)
                throw new ArgumentException("Initial balance cannot be negative");

            AccountNumber = (++_accountNumberSeed).ToString();
            Owner = owner;
            Balance = initialBalance;
            Type = type;
            CreatedDate = DateTime.Now;
            Transactions = new List<TransactionRecord>();

            if (initialBalance > 0)
            {
                Transactions.Add(new TransactionRecord(DateTime.Now, TransactionType.Deposit, initialBalance, "Initial deposit"));
            }
        }

        public virtual void Deposit(decimal amount)
        {
            if (amount <= 0)
                throw new InvalidAccountOperationException("Deposit amount must be positive");

            Balance += amount;
            Transactions.Add(new TransactionRecord(DateTime.Now, TransactionType.Deposit, amount, "Deposit"));
            Console.WriteLine($"Deposited: ${amount}. New balance: ${Balance}");
        }

        public virtual void Withdraw(decimal amount)
        {
            if (amount <= 0)
                throw new InvalidAccountOperationException("Withdrawal amount must be positive");

            if (amount > Balance)
                throw new InsufficientFundsException($"Insufficient funds. Current balance: ${Balance}");

            Balance -= amount;
            Transactions.Add(new TransactionRecord(DateTime.Now, TransactionType.Withdrawal, amount, "Withdrawal"));
            Console.WriteLine($"Withdrawn: ${amount}. New balance: ${Balance}");
        }

        public virtual void Transfer(BankAccount toAccount, decimal amount)
        {
            if (toAccount == null)
                throw new ArgumentNullException(nameof(toAccount));

            if (toAccount == this)
                throw new InvalidAccountOperationException("Cannot transfer to the same account");

            Withdraw(amount);
            toAccount.Deposit(amount);
            
            Transactions.Add(new TransactionRecord(DateTime.Now, TransactionType.Transfer, amount, $"Transfer to {toAccount.AccountNumber}"));
            toAccount.Transactions.Add(new TransactionRecord(DateTime.Now, TransactionType.Transfer, amount, $"Transfer from {AccountNumber}"));
            
            Console.WriteLine($"Transferred ${amount} to account {toAccount.AccountNumber}");
        }

        public virtual void PrintStatement()
        {
            Console.WriteLine($"\n=== Account Statement for {AccountNumber} ===");
            Console.WriteLine($"Owner: {Owner}");
            Console.WriteLine($"Account Type: {Type}");
            Console.WriteLine($"Current Balance: ${Balance:F2}");
            Console.WriteLine($"Created: {CreatedDate:yyyy-MM-dd}");
            Console.WriteLine("\nTransaction History:");
            Console.WriteLine("Date\t\tType\t\tAmount\t\tDescription");
            Console.WriteLine("------------------------------------------------------------");

            foreach (var transaction in Transactions)
            {
                Console.WriteLine($"{transaction.Date:yyyy-MM-dd}\t{transaction.Type,-12}\t${transaction.Amount,-10:F2}\t{transaction.Description}");
            }
            Console.WriteLine("============================================================\n");
        }

        public virtual decimal GetAverageTransactionAmount()
        {
            return Transactions.Any() ? Transactions.Average(t => t.Amount) : 0;
        }

        public IEnumerable<TransactionRecord> GetRecentTransactions(int days = 30)
        {
            var cutoffDate = DateTime.Now.AddDays(-days);
            return Transactions.Where(t => t.Date >= cutoffDate).OrderByDescending(t => t.Date);
        }
    }

    // Derived classes
    public class SavingsAccount : BankAccount, IInterestEarning
    {
        public decimal InterestRate { get; }
        private decimal _interestEarned;

        public SavingsAccount(string owner, decimal initialBalance, decimal interestRate = 0.02m) 
            : base(owner, initialBalance, AccountType.Savings)
        {
            InterestRate = interestRate;
        }

        public void CalculateInterest()
        {
            var interest = Balance * InterestRate;
            _interestEarned += interest;
            Deposit(interest);
            Console.WriteLine($"Interest earned: ${interest:F2}. Total interest: ${_interestEarned:F2}");
        }

        public override void Withdraw(decimal amount)
        {
            if (Balance - amount < 10) // Minimum balance requirement for savings
                throw new InvalidAccountOperationException("Savings account must maintain minimum $10 balance");

            base.Withdraw(amount);
        }
    }

    public class CheckingAccount : BankAccount
    {
        public decimal OverdraftLimit { get; }
        private decimal _overdraftUsed;

        public CheckingAccount(string owner, decimal initialBalance, decimal overdraftLimit = 100) 
            : base(owner, initialBalance, AccountType.Checking)
        {
            OverdraftLimit = overdraftLimit;
        }

        public override void Withdraw(decimal amount)
        {
            if (amount <= 0)
                throw new InvalidAccountOperationException("Withdrawal amount must be positive");

            decimal availableBalance = Balance + OverdraftLimit;
            if (amount > availableBalance)
                throw new InsufficientFundsException($"Insufficient funds. Available: ${availableBalance}");

            if (amount > Balance)
            {
                _overdraftUsed += amount - Balance;
                Console.WriteLine($"Using overdraft: ${amount - Balance:F2}");
            }

            base.Withdraw(amount);
        }

        public decimal GetOverdraftUsed() => _overdraftUsed;
    }

    public class BusinessAccount : BankAccount, IInterestEarning
    {
        public string CompanyTaxId { get; }
        public decimal MonthlyFee { get; }
        private decimal _interestEarned;

        public BusinessAccount(string owner, decimal initialBalance, string taxId, decimal monthlyFee = 25) 
            : base(owner, initialBalance, AccountType.Business)
        {
            CompanyTaxId = taxId;
            MonthlyFee = monthlyFee;
        }

        public void CalculateInterest()
        {
            if (Balance > 10000)
            {
                var interest = Balance * 0.015m; // 1.5% interest for business accounts
                _interestEarned += interest;
                Deposit(interest);
                Console.WriteLine($"Business interest earned: ${interest:F2}");
            }
        }

        public void ApplyMonthlyFee()
        {
            if (Balance >= MonthlyFee)
            {
                Balance -= MonthlyFee;
                Transactions.Add(new TransactionRecord(DateTime.Now, TransactionType.Withdrawal, MonthlyFee, "Monthly fee"));
                Console.WriteLine($"Monthly fee applied: ${MonthlyFee}");
            }
            else
            {
                Console.WriteLine("Insufficient funds to apply monthly fee");
            }
        }
    }

    // Bank management class
    public class Bank
    {
        private List<BankAccount> _accounts;

        public string Name { get; }
        public int TotalAccounts => _accounts.Count;
        public decimal TotalAssets => _accounts.Sum(a => a.Balance);

        public Bank(string name)
        {
            Name = name;
            _accounts = new List<BankAccount>();
        }

        public BankAccount OpenAccount(string owner, AccountType type, decimal initialDeposit = 0, params object[] parameters)
        {
            BankAccount account = type switch
            {
                AccountType.Savings => new SavingsAccount(owner, initialDeposit, 
                    parameters.Length > 0 ? (decimal)parameters[0] : 0.02m),
                AccountType.Checking => new CheckingAccount(owner, initialDeposit, 
                    parameters.Length > 0 ? (decimal)parameters[0] : 100m),
                AccountType.Business => new BusinessAccount(owner, initialDeposit, 
                    parameters.Length > 0 ? (string)parameters[0] : "N/A",
                    parameters.Length > 1 ? (decimal)parameters[1] : 25m),
                _ => throw new ArgumentException("Invalid account type")
            };

            _accounts.Add(account);
            Console.WriteLine($"Created {type} account {account.AccountNumber} for {owner} with initial deposit ${initialDeposit}");
            return account;
        }

        public bool CloseAccount(string accountNumber)
        {
            var account = _accounts.FirstOrDefault(a => a.AccountNumber == accountNumber);
            if (account != null)
            {
                _accounts.Remove(account);
                Console.WriteLine($"Closed account {accountNumber} for {account.Owner}");
                return true;
            }
            return false;
        }

        public BankAccount FindAccount(string accountNumber)
        {
            return _accounts.FirstOrDefault(a => a.AccountNumber == accountNumber);
        }

        public void ProcessEndOfMonth()
        {
            Console.WriteLine($"\n=== Processing end of month for {Name} ===");
            
            foreach (var account in _accounts)
            {
                if (account is IInterestEarning interestAccount)
                {
                    interestAccount.CalculateInterest();
                }

                if (account is BusinessAccount businessAccount)
                {
                    businessAccount.ApplyMonthlyFee();
                }
            }
        }

        public void GenerateBankReport()
        {
            Console.WriteLine($"\n=== {Name} Bank Report ===");
            Console.WriteLine($"Total Accounts: {TotalAccounts}");
            Console.WriteLine($"Total Assets: ${TotalAssets:F2}");
            
            var accountsByType = _accounts.GroupBy(a => a.Type);
            foreach (var group in accountsByType)
            {
                Console.WriteLine($"\n{group.Key} Accounts: {group.Count()}");
                Console.WriteLine($"Total {group.Key} Balance: ${group.Sum(a => a.Balance):F2}");
            }
        }

        public IEnumerable<BankAccount> GetAccountsByOwner(string owner)
        {
            return _accounts.Where(a => a.Owner.Equals(owner, StringComparison.OrdinalIgnoreCase));
        }
    }

    // Main program
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== Bank Management System ===\n");

            // Create bank
            var bank = new Bank("City Bank");

            try
            {
                // Open various accounts
                var savings1 = bank.OpenAccount("John Doe", AccountType.Savings, 1000, 0.025m);
                var checking1 = bank.OpenAccount("John Doe", AccountType.Checking, 500, 200m);
                var business1 = bank.OpenAccount("ABC Corp", AccountType.Business, 5000, "TAX-12345", 50m);
                var savings2 = bank.OpenAccount("Jane Smith", AccountType.Savings, 2000);

                Console.WriteLine("\n--- Performing Transactions ---");

                // Perform transactions
                savings1.Deposit(200);
                savings1.Withdraw(100);
                checking1.Deposit(300);
                savings1.Transfer(checking1, 150);

                // Try to withdraw more than balance (should use overdraft)
                checking1.Withdraw(800);

                // This will throw exception
                try
                {
                    savings1.Withdraw(2000);
                }
                catch (InsufficientFundsException ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                }

                Console.WriteLine("\n--- Account Statements ---");
                savings1.PrintStatement();
                checking1.PrintStatement();

                Console.WriteLine("\n--- End of Month Processing ---");
                bank.ProcessEndOfMonth();

                Console.WriteLine("\n--- Bank Report ---");
                bank.GenerateBankReport();

                Console.WriteLine("\n--- Customer Portfolio ---");
                var johnsAccounts = bank.GetAccountsByOwner("John Doe");
                foreach (var account in johnsAccounts)
                {
                    Console.WriteLine($"{account.Type} Account {account.AccountNumber}: ${account.Balance:F2}");
                }

                // Demonstrate LINQ queries
                Console.WriteLine("\n--- Account Analytics ---");
                var highBalanceAccounts = bank.GetAccounts()
                    .Where(a => a.Balance > 1000)
                    .OrderByDescending(a => a.Balance);

                Console.WriteLine("High Balance Accounts (> $1000):");
                foreach (var account in highBalanceAccounts)
                {
                    Console.WriteLine($"{account.Owner}'s {account.Type}: ${account.Balance:F2}");
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
            }

            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }
    }

    // Extension method for Bank class
    public static class BankExtensions
    {
        public static IEnumerable<BankAccount> GetAccounts(this Bank bank)
        {
            // This would normally be in the Bank class, but demonstrating extension methods
            return typeof(Bank).GetField("_accounts", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.GetValue(bank) as IEnumerable<BankAccount> ?? Enumerable.Empty<BankAccount>();
        }
    }
}