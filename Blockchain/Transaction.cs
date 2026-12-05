using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Blockchain
{
    public class Transaction
    {
        public string Id {  get; set; }

        public string From { get; set; }

        public string To { get; set; }

        public decimal Amount { get; set; }

        public DateTime TimeStamp { get; set; }

        public byte[] PublicKey { get; set; }

        public byte[] Signature { get; set; }

        public bool IsCoinbase { get; set; }

        public Transaction(string from,string to, decimal amount, byte[] publicKey)
        {
            Id=Guid.NewGuid().ToString();
            From = from;
            To = to;
            Amount = amount;
            PublicKey = publicKey;
            TimeStamp = DateTime.Now;
            IsCoinbase = false;
        }

        public static Transaction CreateCoinbaseTransaction(string minerAddress,decimal amount)
        {
            var tx = new Transaction("COINBASE", minerAddress, amount, null);
            tx.IsCoinbase = true;
            return tx;
        }

        public string ToRawString()
        {
            return $"{Id}|{From}|{To}|{Amount}|{TimeStamp}";
        }

        public override string ToString()
        {
            return $"Transaction ID: {Id}, From: {From}, To: {To}, Amount: {Amount}, Timestamp: {TimeStamp}";
        }

        public byte[] GetDataToSign()
        {
            string dataToSign = $"{From}|{To}|{Amount}|{TimeStamp}";
            return Encoding.UTF8.GetBytes(dataToSign);
        }
    }
}
