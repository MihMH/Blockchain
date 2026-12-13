using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Blockchain
{
    public class Mempool
    {
        private readonly List<Transaction> _transactions;

        private readonly TransactionService _transactionService;

        public Mempool(TransactionService transactionService)
        {
            _transactions = new List<Transaction>();
            _transactionService = transactionService;
        }

        public int Count => _transactions.Count;

        public IReadOnlyList<Transaction> Pending => _transactions.AsReadOnly();

        public (bool isValid, string errorMessage) AddTransaction(Transaction transaction)
        {
            var validationResult = _transactionService.ValidateTransaction(transaction);
            if (!validationResult.isValid)
            {
                return (false, validationResult.errorMessage);
            }
            if(_transactions.Any(t=> t.Id == transaction.Id))
            {
                return (false, "Transaction already exists in the mempool.");
            }
            _transactions.Add(transaction);
            return (true, null);
        }

        public (bool isValid, string errorMessage) AddCoinbaseTransaction(Transaction transaction)
        {
            if (!transaction.IsCoinbase)
            {
                return (false, "Transaction is not a coinbase transaction.");
            }
            if (_transactions.Any(t => t.IsCoinbase))
            {
                return (false, "A coinbase transaction already exists in the mempool.");
            }
            _transactions.Insert(0, transaction);
            return (true, null);
        }
        public List<Transaction> PeekTransactions(int max)
        {
            List<Transaction> transactions=_transactions.OrderByDescending(order => order.Fee).ToList();
            if (transactions.Count > 0 && transactions[0].IsCoinbase)
            {
                return transactions.Take(max).ToList();
            }
            else
            {
                var coinbaseTransaction = _transactions.FirstOrDefault(t => t.IsCoinbase);
                if (coinbaseTransaction != null)
                {
                    transactions.Remove(coinbaseTransaction);
                    transactions.Insert(0, coinbaseTransaction);
                }
                return transactions.Take(max).ToList();
            }
        }

        public void RemoveTransactions(List<Transaction> transactions)
        {
            var idsToRemove = new HashSet<string>(transactions.Select(t => t.Id));
            _transactions.RemoveAll(t => idsToRemove.Contains(t.Id));
        }

    }
}
