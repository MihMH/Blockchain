using Blockchain;


var blockChainService4 = new BlockChain();
var displayService = new BlockChainDisplayService();



var transactionService= new TransactionService();
var walletService= new WalletService();
var balanceService = new BalanceService();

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
    Console.WriteLine("2. Add Transaction");
    Console.WriteLine("3. Display Chain");
    Console.WriteLine("4. Display Transactions");
    Console.WriteLine("5. Validate Chain");
    Console.WriteLine("7. Display Wallet Balances");
    Console.WriteLine("8. Exit");
    var enter=Console.ReadLine();
    switch (enter)
    {
        case "1":
            if (miningTask is { IsCompleted: false })
            {
                Console.WriteLine("A block is already being mined.");
                break;
            }

            miningTask = blockChainService4.MineBlock(alicewallet.Address);
            Console.WriteLine("Block mining started. You can continue using the menu.");
            break;
        case "2":
            blockChainService4.Mempool.AddTransaction(transactionService.CreateTransaction(alicewallet.Address, bobwallet.Address, 10, alicewallet));
            break;
        case "3":
            displayService.DisplayChain(blockChainService4);
            break;
        case "4":
            displayService.DisplayMempool(blockChainService4.Mempool.Pending.ToList());
            break;

        case "5":
            var isValid = blockChainService4.IsChainValid();
            Console.WriteLine($"Is chain valid? {isValid}");
            break;

        case "7":
            Console.WriteLine("Wallet Balances:");
            Console.WriteLine($"Bob's balance: {balanceService.GetBalance(bobwallet.Address,blockChainService4.Chain)}");
            Console.WriteLine($"Alice's balance: {balanceService.GetBalance(alicewallet.Address,blockChainService4.Chain)}");
            Console.WriteLine($"Charlie's balance: {balanceService.GetBalance(charliewallet.Address,blockChainService4.Chain)}");
            break;
        case "8":
            return;
        default:
            Console.WriteLine("Invalid option. Please try again");
            break;

    }
}

