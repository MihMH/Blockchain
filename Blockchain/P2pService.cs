using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Blockchain
{
    public class P2pService
    {



        private readonly BlockChain _blockchain;

        private readonly MerkleService _merkleService;

         
        private readonly TcpListener _listener;

        private readonly int _Port;

        private readonly List<(string ip, int port)> _peers;

        public List<(string ip, int port)> knownPeers=new();
        public P2pService(BlockChain blockchain, int port)
        {
            _blockchain = blockchain;
            _listener = new TcpListener(IPAddress.Any, port);
            _peers = new List<(string ip, int port)>();
            _Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        }

        public void AddPeer(string ip, int port)
        {
            _peers.Add((ip, port));
        }
        public async Task HandleKnownPeers(List<(string ip, int port)> peers=null)
        {
            peers ??= _peers;
            var newlyAdded = new List<(string ip, int port)>();
            if (knownPeers.Count == 0)
            {
                knownPeers.Add(("127.0.0.1", _Port));
                newlyAdded.Add(("127.0.0.1", _Port));
            }
            foreach (var peer in _peers)
            {




                // Add повертає true лише якщо адреса ще не була в списку.
                if (!knownPeers.Contains(peer))
                {
                    knownPeers.Add(peer);
                    newlyAdded.Add(peer);
                }
                Console.WriteLine($"test stop 1 {peer.port}");
            }
            
            // Немає нових адрес — нічого не пересилаємо.
            if (newlyAdded.Count == 0)
                return;

            // Поширюємо лише нові адреси, не назад відправнику.
            foreach (var peer in knownPeers)
            {
                if (peer.port == _Port)
                    continue;

                await SendPeersAsync(knownPeers, peer.ip, peer.port);
            }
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
                using var client = await _listener.AcceptTcpClientAsync();
                var streamReader = new StreamReader(client.GetStream());

                var jsonData = await streamReader.ReadToEndAsync();
                if(jsonData!= null&& jsonData.Length > 0)
                {
                    using var FullJson = JsonDocument.Parse(jsonData);
                    var root = FullJson.RootElement;
                    if (root.ValueKind == JsonValueKind.Array)
                    {
                        var peers = JsonSerializer.Deserialize<List<(string ip, int port)>>(jsonData);
                        if (peers != null)
                        {

                            await HandleKnownPeers(peers);
                            
                        }
                    }
                    else if(root.ValueKind == JsonValueKind.Object)
                    {
                        var message = JsonSerializer.Deserialize<NetworkMessage>(jsonData);
                        if (message != null)
                        {
                            var responce = ProcessMessage(message);
                            if (responce != null)
                            {
                                var writer = new StreamWriter(client.GetStream());
                                await writer.WriteAsync(JsonSerializer.Serialize(responce));
                                await writer.FlushAsync();
                            }
                        }
                    }

                }
            }
        }
        public async Task GetThisKnownPeers()
        {
            foreach (var peer in knownPeers)
            {
                Console.WriteLine($"Peer Ip: {peer.ip}, port: {peer.port}");
            }
        }
        public async Task GetKnownPeers(string ip,int port)
        {
            await GetPeers(ip, port);
            foreach(var peer in knownPeers)
            {
                Console.WriteLine($"Peer Ip: {peer.ip}, port: {peer.port}");
            }
        }
        public async Task SyncChainAsync()
        {
            foreach (var peer in _peers)
            {
                await SendMessageAsync("CHAIN", "", peer.ip, peer.port);
            }
        }
        public void StartListening()
        {
            _listener.Start();
            Task.Run(() => ListenAsync());
        }
        //public async Task MerkleProof(string transactionID)
        //{
        //    foreach (var peer in _peers)
        //    {
        //        await SendMessageAsync("MERKLE_PROOF", $"{transactionID}", peer.ip, peer.port);

        //    }
        //}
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
                case "CHAIN":
                    var newChain = networkMessage.Data.Deserialize<List<Block>>();
                    if (newChain != null)
                    {
                        lock (_blockchain)
                        {
                            _blockchain.TryReplaceChain(newChain);
                        }
                    }
                    break;
                case "GET_PEERS":
                    var jsonPeers = JsonSerializer.SerializeToElement(knownPeers);
                    Console.WriteLine("get peers message sending");
                    return new NetworkMessage()
                    {
                        Type="PEERS",
                        Data=jsonPeers
                    };
                    break;
                //case "MERKLE_PROOF":
                //    var Chain = ProcessMessage(new NetworkMessage { Type = "GET_CHAIN", Data = JsonSerializer.SerializeToElement("")});
                //    var result = _merkleService.VerifyMerkleProof(JsonSerializer.Deserialize<String>(networkMessage.Data), JsonSerializer.Deserialize<List<Block>>(Chain.Data));
                //    Console.WriteLine($"Is Merkle Proof for transaction id {JsonSerializer.Deserialize<String>(networkMessage.Data)}: {result}");
                //    return new NetworkMessage()
                //    {
                //        Type = "MERKLE_PROOF",
                //        Data = JsonSerializer.SerializeToElement(result),
                //    };
                //    break;
                default:
                    Console.WriteLine($"Unknown message type: {networkMessage.Type}");
                    break;
            }
            return null;
        }
        public async Task SendPeersAsync(List<(string ip, int port)> peers,string ipAddress,int port)
        {
            var jsonData = JsonSerializer.Serialize(peers);
            var bytesToSend = Encoding.UTF8.GetBytes(jsonData);
            using (var client = new TcpClient())
            {
                try
                {
                    await client.ConnectAsync(ipAddress, port);
                    var userStream = client.GetStream();
                    await userStream.WriteAsync(bytesToSend, 0, bytesToSend.Length);
                    client.Client.Shutdown(SocketShutdown.Send);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error sending messages to {ipAddress}: {port} - {ex.Message}");
                }


            }
            
        }
        public async Task GetPeers(string ipAddress,int port)
        {

            var message = new NetworkMessage
            {
                Type = "GET_PEERS",
                Data = JsonSerializer.SerializeToElement("")
            };
            var jsonData = JsonSerializer.Serialize(message);
            var bytesToSend = Encoding.UTF8.GetBytes(jsonData);
            
            using (var client = new TcpClient())
            {
                try
                {
                    await client.ConnectAsync(ipAddress, port);
                    var userStream = client.GetStream();
                    await userStream.WriteAsync(bytesToSend, 0, bytesToSend.Length);
                    client.Client.Shutdown(SocketShutdown.Send);
                    
                    using (var networkReader = new StreamReader(userStream))
                    {
                        var responseJson = await networkReader.ReadToEndAsync();
                        if (!string.IsNullOrEmpty(responseJson))
                        {
                            var responseMessage = JsonSerializer.Deserialize<NetworkMessage>(responseJson);
                            if (responseMessage != null)
                            {
                                Console.WriteLine(responseMessage.Data);
                                Console.WriteLine(JsonSerializer.Deserialize<List<(string ip, int port)>>(responseMessage.Data));
                                knownPeers = JsonSerializer.Deserialize<List<(string ip,int port)>>(responseMessage.Data);

                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error sending messages to {ipAddress}: {port} - {ex.Message}");
                }


            }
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
                            var responseMessage = JsonSerializer.Deserialize<NetworkMessage>(responseJson);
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
