using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Blockchain
{
    public class HashingService
    {
        public string ComputeHash(string data)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes=Encoding.UTF8.GetBytes(data);
                var hashbBytes=sha256.ComputeHash(bytes);
                return BitConverter.ToString(hashbBytes).Replace("-", "").ToLower();
            }
        }
        public string ComputeBlockHash(Block block)
        {
            var blockDara = $"{block.Index}{block.PrevHash}{block.TimeStamp.ToString("o")}{block.MerkleRoot}{block.Nonce}{block.Difficulty}";
            return ComputeHash(blockDara);
        }
    }
}
