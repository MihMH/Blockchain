using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Blockchain
{
    public class BlockChainDisplayService
    {
        public void DisplayChain(BlockChain blockChain)
        {
            Console.WriteLine("BlockChain:");
                foreach(var block in blockChain.Chain)
            {
                Console.WriteLine($"Index: {block.Index}");
                Console.WriteLine($"Hash: {block.Hash}");
                Console.WriteLine($"Previous Hash: {block.PrevHash}");
                Console.WriteLine($"TimeStamp: {block.TimeStamp}");
                Console.WriteLine($"Nonce: {block.Nonce}");
                Console.WriteLine($"Mining Duration: {block.MiningDuration} seconds");
                foreach(var transaction in block.Transactions)
                {
                    Console.WriteLine($"Transaction: ID{transaction.Id} From {transaction.From} To {transaction.To} Amount {transaction.Amount} Fee {transaction.Fee}");
                }
                Console.WriteLine(new string('-',30));
            }
        }

        public void PrintTransactionHistory(BlockChain blockChain, Wallet wallet)
        {
            Console.WriteLine($"Transaction History for Wallet: {wallet.Address}");
            foreach (var block in blockChain.Chain)
            {
                foreach (var transaction in block.Transactions)
                {
                    if (transaction.From == wallet.Address || transaction.To == wallet.Address)
                    {
                        Console.WriteLine($"Transaction ID: {transaction.Id}, From: {transaction.From}, To: {transaction.To}, Amount: {transaction.Amount}, Timestamp: {transaction.TimeStamp}");
                    }
                }
            }
        }

        public void DisplayMempool(List<Transaction> mempool)
        {
            Console.WriteLine("Pending Transactions inMempool:");
            foreach (var transaction in mempool)
            {
                Console.WriteLine($"Transaction: From {transaction.From} To {transaction.To} Amount {transaction.Amount}");
            }
        }


    }
}
