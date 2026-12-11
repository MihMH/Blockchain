using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Blockchain
{
    public class Block
    {
        public int Index { get; set; }

        public string Hash { get; set; }

        public List<Transaction> Transactions { get; set; }

        public string PrevHash { get; set; }

        public DateTime TimeStamp { get; set; }
        
        public int Nonce { get; set; }
        public decimal MiningDuration { get; set; }

        public string MerkleRoot { get; set; }

        public int Difficulty { get; set; }
    }
}
