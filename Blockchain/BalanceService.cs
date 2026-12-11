using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Blockchain
{
    public class BalanceService
    {
        public decimal GetBalance(string address, List<Block> chain)
        {
            decimal balance = 0;
            foreach (var block in chain)
            {
                foreach (var transaction in block.Transactions)
                {
                    if (transaction.From == address)
                    {
                        balance -= transaction.Amount;
                    }
                    if (transaction.To == address)
                    {
                        balance += transaction.Amount;
                    }
                }
            }
            return balance;
        }
        public decimal GetTotalBalance(List<Wallet> wallets, List<Block> chain)
        {
            decimal totalBalance = 0;
            foreach (var wallet in wallets)
            {
                totalBalance += GetBalance(wallet.Address, chain);
            }
            return totalBalance;
        }
        public Dictionary<string, decimal> GetEachBalance(List<Wallet> wallets, List<Block> chain)
        {
            //create a Dictionary to store each wallet's balance
            var balances = new Dictionary<string, decimal>();
            foreach (var wallet in wallets)
            {
                var balance = GetBalance(wallet.Address, chain);
                balances[wallet.Address] = balance;
              
            }
            return balances;
        }
        public decimal GetTotalFees(List<Block> chain)
        {
            decimal totalFees = 0;
            foreach (var block in chain)
            {
                foreach (var transaction in block.Transactions)
                {
                    totalFees += transaction.Fee;
                }
            }
            return totalFees;
        }
        public decimal GetTotalMinedCoins(List<Block> chain)
        {
            decimal totalMinedCoins = 0;
            foreach (var block in chain)
            {
                foreach (var transaction in block.Transactions)
                {
                    if (transaction.IsCoinbase)
                    {
                        totalMinedCoins += transaction.Amount;
                    }
                }
            }
            return totalMinedCoins;
        }
        public bool HasSufficientBalance(string address, decimal amount, string transactionId, List<Block> chain, List<Transaction> mempool)
        {
            var balance = GetBalance(address, chain);
            foreach(var transaction in mempool)
            {

                if(transaction.Id == transactionId)
                {
                    continue;
                }   
                if (transaction.From == address)
                {
                    balance -= transaction.Amount+transaction.Fee;
                }
                if(transaction.To == address)
                {
                    balance += transaction.Amount;
                }
            }

            return balance >= amount;
        }
    }
}
