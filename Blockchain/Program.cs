using Blockchain;


var blockChainService4 = new BlockChain();
var displayService = new BlockChainDisplayService();



var transactionService= new TransactionService();
var walletService= new WalletService();
var balanceService = new BalanceService();
Console.WriteLine("Введіть порт свого вузла:");
var port = int.Parse(Console.ReadLine());

Console.WriteLine("Введіть порт іншого вузла:");
var otherPort = int.Parse(Console.ReadLine());

var p2pService = new P2pService(blockChainService4, port);
p2pService.StartListening();
p2pService.AddPeer("127.0.0.1", otherPort);
;
var bobwallet = walletService.CreateWallet("Bob");
var alicewallet = walletService.CreateWallet("Alice");
var charliewallet = walletService.CreateWallet("Carlie");
Task? miningTask = null;


while (true)
{
    if (miningTask is { IsCompleted: true })
    {
        try
        {
            miningTask.GetAwaiter().GetResult();
            Console.WriteLine("Block mining completed.");
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Mining failed: {exception.Message}");
        }

        miningTask = null;
    }

    Console.WriteLine("Select an option");
    Console.WriteLine("1. Mine Block");
    Console.WriteLine("2. Mine Block Async");
    Console.WriteLine("3. Add Transaction");
    Console.WriteLine("4. Get Current mining Reward");
    Console.WriteLine("5. Display Chain");
    Console.WriteLine("6. Display Transactions");
    Console.WriteLine("7. Validate Chain");
    Console.WriteLine("8. Create a Test Transaction and Validate it");
    Console.WriteLine("9. Display Wallet Balances");
    Console.WriteLine("10. Economy Audit");
    Console.WriteLine("11. Blockchain Audit");
    Console.WriteLine("12. Sync Chain");
    Console.WriteLine("13. Exit");
        var enter=Console.ReadLine();
        switch (enter)
        {
            case "1":
    
                var newblock=blockChainService4.MineBlock(alicewallet.Address);
                await p2pService.SendBroadcastAsync("Block", newblock);
                break;
            case "2":
                if (miningTask is { IsCompleted: false })
                {
                    Console.WriteLine("A block is already being mined.");
                    break;
                }
    
                miningTask = blockChainService4.MineBlockAsync(alicewallet.Address);
                Console.WriteLine("Block mining started. You can continue using the menu.");
                break;
            case "3":
                Console.WriteLine("Enter amount to transfer: ");
                var amountInput = Console.ReadLine();
                Console.WriteLine("Enter fee for the transaction: ");
                var feeInput = Console.ReadLine();
                blockChainService4.Mempool.AddTransaction(transactionService.CreateTransaction(alicewallet.Address, bobwallet.Address, decimal.Parse(amountInput), alicewallet, decimal.Parse(feeInput)));
                break;
            case "4":
                Console.WriteLine($"Current mining reward: {blockChainService4.GetCurrentReward()}");
                break;
            case "5":
                displayService.DisplayChain(blockChainService4);
                break;
            case "6":
                displayService.DisplayMempool(blockChainService4.Mempool.Pending.ToList());
                break;
    
            case "7":
                var isValid = blockChainService4.IsChainValid(blockChainService4.Chain);
                Console.WriteLine($"Is chain valid? {isValid}");
                break;
            case "8":
                var transaction = transactionService.CreateTransaction(alicewallet.Address, bobwallet.Address, 10, alicewallet, 5);
                transaction.Signature=bobwallet.Sign(transaction.GetDataToSign());
                Console.WriteLine("Transaction created by Alice and Bob signed it.");
                Console.WriteLine($"Is transaction valid? {transactionService.ValidateTransaction(transaction).isValid}");
                break;
            case "9":
                Console.WriteLine("Wallet Balances:");
                Console.WriteLine($"Bob's balance: {balanceService.GetBalance(bobwallet.Address,blockChainService4.Chain)}");
                Console.WriteLine($"Alice's balance: {balanceService.GetBalance(alicewallet.Address,blockChainService4.Chain)}");
                Console.WriteLine($"Charlie's balance: {balanceService.GetBalance(charliewallet.Address,blockChainService4.Chain)}");
                break;
        case "10":
            var totalBalance = balanceService.GetTotalBalance(new List<Wallet> { alicewallet, bobwallet, charliewallet }, blockChainService4.Chain);
            var eachBalance = balanceService.GetEachBalance(new List<Wallet> { alicewallet, bobwallet, charliewallet }, blockChainService4.Chain);
            var totalFees = balanceService.GetTotalFees(blockChainService4.Chain);
            var totalMinedCoins = balanceService.GetTotalMinedCoins(blockChainService4.Chain);
            Console.WriteLine($"Total Balance of all wallets: {totalBalance}");
            foreach (var balance in eachBalance)
            {
                Console.WriteLine($"Wallet: {balance.Key}, Balance: {balance.Value}");
            }
            Console.WriteLine($"Total Fees Paid: {totalFees}");
            Console.WriteLine($"Total Mined Coins (excluding fees): {totalMinedCoins}");
            break;
        case "11":
            var auditResult = blockChainService4.AuditBlockchain(blockChainService4.Chain);
            if(auditResult.index==-1)
            {
                Console.WriteLine("Blockchain is valid.");
            }
            else
            {
                Console.WriteLine($"Blockchain is invalid: {auditResult.error} at index {auditResult.index}");
            }
            blockChainService4.Chain[2].Transactions[0].Amount += 100;
            Console.WriteLine("Changed transaction amount in block 2.");
            auditResult = blockChainService4.AuditBlockchain(blockChainService4.Chain);
            if (auditResult.index == -1)
            {
                Console.WriteLine("Blockchain is valid.");
            }
            else
            {
                Console.WriteLine($"Blockchain is invalid: {auditResult.error} at index {auditResult.index}");
            }
            break;
        case "12":
            await p2pService.SyncChainAsync();
            break;
        case "13":
            return;
        default:
            Console.WriteLine("Invalid option. Please try again");
            break;

    }
}

