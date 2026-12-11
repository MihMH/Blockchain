using System;
using System.Diagnostics;

namespace Blockchain
{
    public class MiningService
    {
        private HashingService _hashingService;
        

        public MiningService(HashingService Hashingservice)
        {
            _hashingService = Hashingservice;
            
        }

        public void MineBlock(Block block, int difficulty)
        {
            var target = new string('0', difficulty);
            var nonce = 0;
            var startTime = Stopwatch.StartNew();
            while (true)
            {
                block.Nonce = nonce;
                var hash = _hashingService.ComputeBlockHash(block);
                if (hash.StartsWith(target, StringComparison.Ordinal))
                {
                    block.Hash = hash;
                    break;
                }
                nonce++;
            }
            startTime.Stop();
            block.MiningDuration = (decimal)startTime.Elapsed.TotalSeconds;
        }

        public void AsyncMineBlock(Block block, int difficulty)
        {
            MineBlockAsync(block, difficulty).GetAwaiter().GetResult();
        }

        public async Task MineBlockAsync(Block block, int difficulty)
        {
            var workerCount = Math.Max(1, Environment.ProcessorCount);
            var target = new string('0', difficulty);
            var startTime = Stopwatch.StartNew();
            var resultSource = new TaskCompletionSource<(int Nonce, string Hash)>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            using var cancellationSource = new CancellationTokenSource();
            var workers = Enumerable.Range(0, workerCount)
                .Select(workerId => Task.Run(() => SearchNonce(
                    block, difficulty, target, workerId, workerCount,
                    cancellationSource, resultSource)))
                .ToArray();

            await Task.WhenAll(workers);

            var result = await resultSource.Task;
            block.Nonce = result.Nonce;
            block.Hash = result.Hash;
            startTime.Stop();
            block.MiningDuration = (decimal)startTime.Elapsed.TotalSeconds;
        }

        private void SearchNonce(
            Block block,
            int difficulty,
            string target,
            int workerId,
            int workerCount,
            CancellationTokenSource cancellationSource,
            TaskCompletionSource<(int Nonce, string Hash)> resultSource)
        {
            for (var nonce = workerId; !cancellationSource.IsCancellationRequested; nonce += workerCount)
            {
                var candidate = new Block
                {
                    Index = block.Index,
                    Transactions = block.Transactions,
                    PrevHash = block.PrevHash,
                    TimeStamp = block.TimeStamp,
                    Nonce = nonce,
                    Difficulty = difficulty
                };

                var hash = _hashingService.ComputeBlockHash(candidate);
                if (hash.StartsWith(target, StringComparison.Ordinal))
                {
                    if (resultSource.TrySetResult((nonce, hash)))
                    {
                        cancellationSource.Cancel();
                    }

                    return;
                }
            }
        }
    }
}
