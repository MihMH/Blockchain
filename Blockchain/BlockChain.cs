using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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

        private readonly WalletService _walletService;

        private readonly BalanceService _balanceService;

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
            _walletService = new WalletService();
            _balanceService= new BalanceService();
            AddGenesisBlock();
        }

        private void AddGenesisBlock()
        {
            var genesisBlock = new Block
            {
                Index = 0,
                Transactions=new List<Transaction>(),
                PrevHash="0",
                TimeStamp = DateTime.Parse("2023-06-01"),
            };
            _miningService.MineBlock(genesisBlock, 1);
            Chain.Add(genesisBlock);
        }

        public async Task MineBlock(string minerAddress)
        {
            var pendingTransactions=Mempool.PeekTransactions(maxTransactionsPerBlock);
            if(pendingTransactions.Count == 0)
            {
                Console.WriteLine("No transactions to mine.");
                return;
            }

            var coinbaseTransaction = Transaction.CreateCoinbaseTransaction(minerAddress, _miningReward);
            pendingTransactions.Insert(0, coinbaseTransaction);
            await AddBlock(pendingTransactions);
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
        private async Task AddBlock(List<Transaction> transactions)
        {
            foreach (var tx in transactions)
            {
                var isValid = _transactionService.ValidateTransaction(tx);
                if (!isValid.isValid)
                {
                    throw new ArgumentException($"Invalid transaction: {isValid.errorMessage}");
                }
                var balanceCheck = _transactionService.ValidateBalance(tx, Chain, transactions);
                if (!balanceCheck.isvalid)
                {
                    throw new ArgumentException($"Invalid transaction: {balanceCheck.errorMessage}");
                }
            }
            var transactionCopy=new List<Transaction>(transactions);

            var lastBlock = Chain[Chain.Count - 1];
            var newBlock = new Block
            {
                Index = lastBlock.Index + 1,
                Transactions = transactionCopy,
                PrevHash = lastBlock.Hash,
                TimeStamp = DateTime.Now,
                Difficulty =_difficulty
            };
            await _miningService.MineBlockAsync(newBlock, _difficulty);
            Chain.Add(newBlock);
            AdjustDifficulty();
        }

        public bool IsChainValid()
        {
            for(int i=1; i<Chain.Count; i++)
            {
                var currentBlock = Chain[i];
                var previousBlock = Chain[i - 1];

                if (currentBlock.Index == 0)
                {
                    continue;
                }
                if (currentBlock.Hash != _hashingService.ComputeHash(currentBlock))
                {
                    return false;
                }
                if (currentBlock.PrevHash != previousBlock.Hash)
                {
                    return false;
                }
                if(currentBlock.Hash.Substring(0, Difficulty) != new string('0', Difficulty))
                {
                    return false;
                }
            }
            return true;
        }
        public decimal GetBalance(string address)
        {
            return _balanceService.GetBalance(address, Chain);
        }
    }
}
