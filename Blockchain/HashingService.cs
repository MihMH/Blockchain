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
        public string ComputeHash(Block block)
        {

            var stringTrassactionRaw = string.Concat(block.Transactions.Select(testc => testc.ToRawString()));

            var blockData = $"{block.Index}{block.PrevHash}{block.TimeStamp}{stringTrassactionRaw}{block.Nonce}{block.Difficulty}";

            return ComputeHash(blockData);
        }
        private string ComputeHash(string input)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes=Encoding.UTF8.GetBytes(input);
                var hashbBytes=sha256.ComputeHash(bytes);
                return BitConverter.ToString(hashbBytes).Replace("-", "").ToLower();
            }
        }
    }
}
