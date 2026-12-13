using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Blockchain
{
    public class P2pService
    {
        private readonly BlockChain _blockchain;


        private readonly TcpListener _listener;

        private readonly List<(string ip, int port)> _peers;

        public P2pService(BlockChain blockchain, int port)
        {
            _blockchain = blockchain;
            _listener = new TcpListener(IPAddress.Any, port);
            _peers = new List<(string ip, int port)>();
        }
        public void AddPeer(string ip, int port)
        {
            _peers.Add((ip, port));
        }
        public async Task SendBroadcastAsync<T>(string type, T data)
        {
            foreach(var peer in _peers)
            {
                await SendMessageAsync(type,data,peer.ip,peer.port);
            }
        }
        public async Task SendBlockAsync(Block block, string ipAddress, int port)
        {
            using (var client = new TcpClient())
            {
                await client.ConnectAsync(ipAddress, port);
                using (var stream = client.GetStream())
                {
                    var blockData = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(block));
                    await stream.WriteAsync(blockData, 0, blockData.Length);
                }
            }
        }
        private async Task ListenAsync()
        {
            while(true)
            {
                var client = await _listener.AcceptTcpClientAsync();
                var streamReader = new StreamReader(client.GetStream());

                var jsonData = await streamReader.ReadToEndAsync();
                if(jsonData!= null&& jsonData.Length > 0)
                {
                    var message = JsonSerializer.Deserialize<NetworkMessage>(jsonData);
                    if (message != null)
                    {
                        var responce=ProcessMessage(message);
                        if (responce != null)
                        {
                            var responceJson = JsonSerializer.Serialize(responce);
                            var streamWriter = new StreamWriter(client.GetStream());
                            await streamWriter.WriteAsync(responceJson);
                            await streamWriter.FlushAsync();
                        }
                    }
                }
            }
        }
        public async Task SyncChainAsync()
        {
            foreach(var peer in _peers)
            {
                var response = await SendMessageAsync("GET_CHAIN", "", peer.ip, peer.port);
                if(response != null && response.Type == "CHAIN")
                {
                    var newChain = response.Data.Deserialize<List<Block>>();
                    if (newChain != null)
                    {
                        lock (_blockchain)
                        {
                            _blockchain.TryReplaceChain(newChain);
                        }
                    }
                }
            }
        }
        public void StartListening()
        {
            _listener.Start();
            Task.Run(() => ListenAsync());
        }
        private NetworkMessage? ProcessMessage(NetworkMessage networkMessage)
        {
            switch (networkMessage.Type)
            {
                case "Block":
                    HandleBlock(networkMessage.Data);
                    break;
                case "GET_CHAIN":
                    return new NetworkMessage()
                    {
                        Type="CHAIN",
                        Data=JsonSerializer.SerializeToElement(_blockchain.Chain)
                    };
                    break;
                default:
                    Console.WriteLine($"Unknown message type: {networkMessage.Type}");
                    break;
            }
            return null;
        }

        public async Task SendMessageAsync<T>(string type, T data, string ipAddress,int port)
        {
            var message = new NetworkMessage
            {
                Type=type,
                Data=JsonSerializer.SerializeToElement(data)
            };
            var jsonData = JsonSerializer.Serialize(message);
            var bytesToSend = Encoding.UTF8.GetBytes(jsonData);
            using(var client=new TcpClient())
            {
                try
                {
                    await client.ConnectAsync(ipAddress, port);
                    var userStream = client.GetStream();
                    await userStream.WriteAsync(bytesToSend, 0, bytesToSend.Length);
                    client.Client.Shutdown(SocketShutdown.Send);

                    using(var networkReader=new StreamReader(userStream))
                    {
                        var responseJson = await networkReader.ReadToEndAsync();
                        if (!string.IsNullOrEmpty(responseJson))
                        {
                            var responseMessage = JsonSerializer.Deserialize<NetworkMessage>(responseJson)
                            if (responseMessage != null)
                            {
                                ProcessMessage(responseMessage);
                            }
                        }
                    }
                }
                catch(Exception ex)
                {
                    Console.WriteLine($"Error sending messages to {ipAddress}: {port} - {ex.Message}");
                }
                

            }
        }

        private void HandleBlock(JsonElement jsonElement)
        {
            var block = jsonElement.Deserialize<Block>();
            if (block != null)
            {
                lock (_blockchain)
                {
                    _blockchain.TryAddBlock(block);
                }
            }
        }
        

    }
}
