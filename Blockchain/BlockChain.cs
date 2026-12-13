using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using static System.Reflection.Metadata.BlobBuilder;

namespace Blockchain
{
    public class BlockChain
    {
        public int _difficulty=1;

        public readonly decimal _targetBlockTime = 2;

        public readonly int _adjustEveryNBlocks = 2;

        private readonly decimal _miningReward = 10;
        private readonly int maxTransactionsPerBlock = 5;

        public List<Block> Chain { get; set; }

        private readonly HashingService _hashingService;

        private readonly MiningService _miningService;

        private readonly BalanceService _balanceService;

        private readonly MerkleService _merkleService;

        public Mempool Mempool { get; private set; }
        private readonly TransactionService _transactionService;
        public int Difficulty { get; private set; }
        public BlockChain()
        {
            Chain = new List<Block>();
            _hashingService = new HashingService();
            _miningService = new MiningService(_hashingService);
            _transactionService= new TransactionService();
            Mempool = new Mempool(_transactionService);
            _merkleService = new MerkleService();
            _balanceService = new BalanceService();
            AddGenesisBlock();
        }

        private void AddGenesisBlock()
        {
            var genesisBlock = new Block
            {
                Index = 0,
                Transactions=new List<Transaction>(),
                PrevHash="0",
                TimeStamp = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                MerkleRoot = _merkleService.ComputeMerkleRoot(new List<Transaction>()),
                Difficulty = _difficulty
            };
            _miningService.MineBlock(genesisBlock, 1);
            Chain.Add(genesisBlock);
        }

        public Block MineBlock(string minerAddress)
        {
            var pendingTransactions = Mempool.PeekTransactions(maxTransactionsPerBlock);
            var totalFee = pendingTransactions.Sum(tx => tx.Fee);

            var coinbaseTransaction = Transaction.CreateCoinbaseTransaction(minerAddress, Halving() + totalFee);
            Mempool.AddCoinbaseTransaction(coinbaseTransaction);
            pendingTransactions = Mempool.PeekTransactions(maxTransactionsPerBlock);
            var newBlock = AddBlock(pendingTransactions);
            Mempool.RemoveTransactions(pendingTransactions);
            return newBlock;
        }

        public async Task MineBlockAsync(string minerAddress)
        {
            var pendingTransactions = Mempool.PeekTransactions(maxTransactionsPerBlock);
            var totalFee = pendingTransactions.Sum(tx => tx.Fee);

            var coinbaseTransaction = Transaction.CreateCoinbaseTransaction(minerAddress, Halving() + totalFee);
            Mempool.AddCoinbaseTransaction(coinbaseTransaction);
            pendingTransactions = Mempool.PeekTransactions(maxTransactionsPerBlock);
            await AddBlockAsync(pendingTransactions);
            Mempool.RemoveTransactions(pendingTransactions);
        }

        private void AdjustDifficulty()
        {
            var recentBlock=Chain.Where(b=>b.Index>0).TakeLast(_adjustEveryNBlocks).ToList();
            if (recentBlock.Count == 0) return;

            var avgTime = recentBlock.Average(b => b.MiningDuration);
            if (avgTime < _targetBlockTime)
            {
                _difficulty++;
                Console.WriteLine($"Difficulty increased to {_difficulty}");
            }
            else if(avgTime > _targetBlockTime)
            {
                _difficulty = Math.Max(1, _difficulty - 1);
                Console.WriteLine($"Difficulty decreased to {_difficulty}");
            }
        }


        private Block AddBlock(List<Transaction> transactions)
        {


            if (!ValidateBlockTransaction(transactions, Chain))
            {
                throw new ArgumentException("Invalid transaction in the block.");
            }

            var transactionCopy = new List<Transaction>(transactions);

            var merkleRoot = _merkleService.ComputeMerkleRoot(transactionCopy);
            var lastBlock = Chain[Chain.Count - 1];
            var newBlock = new Block
            {
                Index = lastBlock.Index + 1,
                Transactions = transactionCopy,
                PrevHash = lastBlock.Hash,
                TimeStamp = DateTime.Now,
                Difficulty = _difficulty,
                MerkleRoot = merkleRoot,
            };
            _miningService.MineBlock(newBlock, _difficulty);
            Chain.Add(newBlock);
            AdjustDifficulty();
            return newBlock;
        }
        private async Task AddBlockAsync(List<Transaction> transactions)
        {
            if (!ValidateBlockTransaction(transactions, Chain))
            {
                throw new ArgumentException("Invalid transaction in the block.");
            }
            var transactionCopy = new List<Transaction>(transactions);

            var merkleRoot = _merkleService.ComputeMerkleRoot(transactionCopy);
            var lastBlock = Chain[Chain.Count - 1];
            var newBlock = new Block
            {
                Index = lastBlock.Index + 1,
                Transactions = transactionCopy,
                PrevHash = lastBlock.Hash,
                TimeStamp = DateTime.Now,
                Difficulty = _difficulty,
                MerkleRoot = merkleRoot,
            };

            await _miningService.MineBlockAsync(newBlock, _difficulty);
            Chain.Add(newBlock);
            AdjustDifficulty();
        }

        public bool IsChainValid(List<Block> chain)
        {
            for(int i=1; i<chain.Count; i++)
            {
                if (!ValidateBlock(chain[i], chain.Take(i).ToList())){
                    return false;
                }
            }
            return true;
        }

        public BigInteger GetChainWork(List<Block> chain)
        {
            BigInteger totalWork = 0;
            foreach(var block in chain)
            {
                totalWork += BigInteger.Pow(16, block.Difficulty);
            }
            return totalWork;
        }
        public (Transaction transaction, int blockId,string message) FindTransactionById(string transactionId)
        {
            var block = Chain.FirstOrDefault(
                b => b.Transactions.Any(tx => tx.Id == transactionId));
            if (block == null)
            {
                var mempoolTransaction = Mempool.Pending.FirstOrDefault(t => t.Id == transactionId);
                if (mempoolTransaction == null)
                {
                    return (null, 0, "Couldn't find the transaction");
                }
                return (mempoolTransaction, -1, "Succesfully found the transaction in mempool");
            }
            else
            {
                var transaction = block.Transactions.FirstOrDefault(tx => tx.Id == transactionId);
                return (transaction, block.Index, "Succesfully found the transaction");
                
            }
            
            
        }
        public bool TryReplaceChain(List<Block> newChain)
        {
            if(newChain==null|| newChain.Count <= Chain.Count)
            {
                return false;
            }
            var mychainWork = GetChainWork(Chain);
            var newChainWork = GetChainWork(newChain);

            if (newChainWork <= mychainWork)
            {
                return false;
            }
            if (!IsChainValid(newChain))
            {
                return false;
            }

            var transactions = Mempool.Pending.Concat(Chain.SelectMany(b => b.Transactions)).Where(t => !t.IsCoinbase).DistinctBy(t => t.Id).ToList();

            Chain = new List<Block>(newChain);
            Mempool.RemoveTransactions(Mempool.Pending.ToList());

            foreach(var item in transactions)
            {
                Mempool.AddTransaction(item);
            }
            return true;
        }

        public bool TryAddBlock(Block block)
        {
            if (!ValidateBlock(block, Chain))
            {
                return false;
            }
            Chain.Add(block);
            return true;
        }
        private void RevalidateMempool()
        {
            var rejectedTransactions = new List<Transaction>();
            foreach(var transaction in Mempool.Pending)
            {
                var validationResult = _transactionService.ValidateTransactionBalance(transaction, Chain, Mempool.Pending.ToList());
                if (!validationResult.isValid)
                {
                    rejectedTransactions.Add(transaction);
                }
            }
            Mempool.RemoveTransactions(rejectedTransactions);
        }
        public decimal GetBalance(string address)
        {
            return _balanceService.GetBalance(address, Chain);
        }
        private bool ValidateBlockTransaction(List<Transaction> transactions, List<Block> chain)
        {
            if (transactions == null || transactions.Count == 0 || transactions.Count > maxTransactionsPerBlock + 1 || transactions.Any(t => t == null))
            {
                return false;
            }
            var coinbaseTransactions = transactions.Where(t => t.IsCoinbase).ToList();
            if(coinbaseTransactions.Count != 1)
            {
                return false;
            }
            foreach(var transaction in transactions.Skip(1))
            {
                if (transaction.IsCoinbase)
                {
                    return false;
                }
                var validationResult = _transactionService.ValidateTransactionBalance(transaction, chain, Mempool.Pending.ToList());
                if (!validationResult.isValid)
                {
                    return false;
                }
            }
            return true;
        }


        public decimal GetCurrentReward()
        {
            int halvingInterval = 5; 
            int halvings = Chain.Count / halvingInterval; 
            decimal currentReward = _miningReward / (decimal)Math.Pow(2, halvings); 
            return currentReward;
        }

        private decimal Halving()
        {
            int halvingInterval = 5; 
            int totalBlocks = Chain.Count; 
            decimal result=_miningReward;
            for (int i = 1; i <= totalBlocks; i++)
            {
                if (i % halvingInterval == 0)
                {
                    result /= 2;
                }
            }
            return result;
        }

        public (int index,string error) AuditBlockchain(List<Block> chain)
        {
            var BlocksCount = chain.Count;
            var TotalTransactions = chain.Sum(b => b.Transactions.Count);
            var TotalAmount = chain.Sum(b => b.Transactions.Sum(t => t.Amount));
            string LargestUser = null;
            var userTransactionCounts = new Dictionary<string, int>();
            foreach (var block in chain)
            {
                foreach (var transaction in block.Transactions)
                {
                    if (!transaction.IsCoinbase)
                    {
                        if (userTransactionCounts.ContainsKey(transaction.From))
                        {
                            userTransactionCounts[transaction.From]++;
                        }
                        else
                        {
                            userTransactionCounts[transaction.From] = 1;
                        }
                    }
                }
            }

            LargestUser = userTransactionCounts.OrderByDescending(kv => kv.Value).FirstOrDefault().Key;

            Console.WriteLine($"Total Blocks: {BlocksCount}");
            Console.WriteLine($"Total Transactions: {TotalTransactions}");
            Console.WriteLine($"Total Amount: {TotalAmount}");
            Console.WriteLine($"Largest User: {LargestUser}");

            foreach (var block in chain)
            {
                if (block.Hash != _hashingService.ComputeBlockHash(block))
                {
                    return (block.Index, "Invalid block hash.");
                }
                if (block.Index > 0 && block.PrevHash != chain[block.Index - 1].Hash)
                {
                    return (block.Index, "Invalid previous block hash.");
                }
                if (block.MerkleRoot != _merkleService.ComputeMerkleRoot(block.Transactions))
                {
                    return (block.Index, "Invalid Merkle root.");
                }
                if(!ValidateBlockTransaction(block.Transactions, chain.Take(block.Index).ToList()))
                {
                    return (block.Index, "Invalid transaction in the block.");
                }
            }
            return (-1, "Blockchain is valid.");
        }
        private bool ValidateBlock(Block block, List<Block> chain)
        {
            if (block == null || block.Transactions == null || block.Transactions.Count == 0)
            {
                return false;
            }
            if(!ValidateBlockTransaction(block.Transactions, chain))
            {
                return false;
            }
            var lastBlock = chain.Last();
            if (block.PrevHash != lastBlock.Hash)
            {
                return false;
            }
            if (block.Hash != _hashingService.ComputeBlockHash(block))
            {
                return false;
            }
            if(block.Hash.Substring(0,block.Difficulty)!=new string('0', block.Difficulty))
            {
                return false;
            }
            if (block.MerkleRoot != _merkleService.ComputeMerkleRoot(block.Transactions))
            {
                return false;
            }
            return true;
        }
    }
}
