using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Blockchain
{
    public class ProofStep
    {
        public string SiblingHash { get; set; }
        public bool SiblingIsLeft { get; set; }
    }
    public class MerkleService
    {
        private readonly HashingService _hashingService=new HashingService();
        public string ComputeMerkleRoot(List<Transaction> transactions)
        {
            
            var transactionHeashes=transactions.Select(t => _hashingService.ComputeHash(t.ToRawString())).ToList();
            if(transactionHeashes.Count==0)
            {
                return string.Empty;
            }
            while(transactionHeashes.Count>1)
            {
                var newLevel=new List<string>();
                for(int i=0;i<transactionHeashes.Count;i+=2)
                {
                    if(i+1<transactionHeashes.Count)
                    {
                        var combinedHash = _hashingService.ComputeHash(transactionHeashes[i] + transactionHeashes[i + 1]);
                        newLevel.Add(combinedHash);
                    }
                    else
                    {
                        newLevel.Add(transactionHeashes[i]);
                    }
                }
                transactionHeashes=newLevel;
            }
            return transactionHeashes[0];
        }
        public bool VerifyMerkleProof(string transactionId, List<Block> chain)
        {
            var proof = MerkleProof(transactionId, chain);
            var result = VerifyProof(transactionId, proof, chain);
            return result;
        }
        public List<(string SiblingHash, bool SiblingIsLeft)> MerkleProof(string transactionId, List<Block> chain)
        {
            var block = chain.FirstOrDefault(
                b => b.Transactions.Any(tx => tx.Id == transactionId));

            if (block == null)
                throw new KeyNotFoundException("Транзакцію в блокчейні не знайдено.");

            var transactions = block.Transactions.ToList();
            int index = transactions.FindIndex(tx => tx.Id == transactionId);

            var level = transactions
                .Select(tx => _hashingService.ComputeHash(tx.ToRawString()))
                .ToList();

            var proof = new List<(string SiblingHash, bool SiblingIsLeft)>();

            while (level.Count > 1)
            {
                if (index % 2 == 0)
                {
                    // Сусід праворуч; якщо його немає — дублюємо останній хеш.
                    int siblingIndex = index + 1;
                    string sibling = siblingIndex < level.Count
                        ? level[siblingIndex]
                        : level[index];

                    proof.Add((sibling, false));
                }
                else
                {
                    // Сусід ліворуч.
                    proof.Add((level[index - 1], true));
                }

                var nextLevel = new List<string>();

                for (int i = 0; i < level.Count; i += 2)
                {
                    string left = level[i];
                    string right = i + 1 < level.Count ? level[i + 1] : left;

                    nextLevel.Add(_hashingService.ComputeHash(left+ right));
                }

                level = nextLevel;
                index /= 2;
            }

            return proof;
        }
        public bool VerifyProof(string transactionId,List<(string SiblingHash, bool SiblingIsLeft)> proof, List<Block> chain)
        {
            var block = chain.FirstOrDefault(
                b => b.Transactions.Any(tx => tx.Id == transactionId));

            if (block == null)
            {
                Console.WriteLine( "Block not found in local chain");
                return false;
            }
            var transaction = block.Transactions.FirstOrDefault(tx => tx.Id == transactionId);
            string currentHash = _hashingService.ComputeHash(transaction.ToRawString());

            foreach (var step in proof)
            {
                currentHash = step.SiblingIsLeft
                    ? _hashingService.ComputeHash(step.SiblingHash+ currentHash)
                    : _hashingService.ComputeHash(currentHash+ step.SiblingHash);
            }

            bool isValid = currentHash == block.MerkleRoot;
            Console.WriteLine(isValid? "Proof is valid" : "Proof is invalid"); 

            return isValid;
        }
    }
}
