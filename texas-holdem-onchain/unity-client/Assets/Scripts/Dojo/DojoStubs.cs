// Temporary stub implementations for Dojo SDK
// Replace these with actual Dojo Unity SDK when available

using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Dojo
{
    public class DojoProvider
    {
        public DojoProvider(string nodeUrl, string worldAddress) { }
    }
    
    public class ToriiClient
    {
        public event Action<string> OnMessage;
        
        public ToriiClient(string toriiUrl, string worldAddress) { }
        
        public async Task Connect() 
        {
            await Task.Delay(100);
            Debug.Log("ToriiClient: Connected (stub)");
        }
        
        public void Subscribe(string[] models) 
        {
            Debug.Log($"ToriiClient: Subscribed to {string.Join(", ", models)} (stub)");
        }
        
        public void Disconnect() 
        {
            Debug.Log("ToriiClient: Disconnected (stub)");
        }
    }
}

namespace Dojo.Starknet
{
    public class FieldElement
    {
        public string Value { get; private set; }
        
        public FieldElement(string value)
        {
            Value = value;
        }
        
        public string Hex() => Value;
    }
    
    public class SigningKey
    {
        public SigningKey(string privateKey) { }
    }
    
    public class Account
    {
        public FieldElement Address { get; private set; }
        
        public Account(DojoProvider provider, SigningKey key, FieldElement address)
        {
            Address = address;
        }
        
        public async Task<Transaction> Execute(Call call)
        {
            await Task.Delay(100);
            return new Transaction { Hash = Guid.NewGuid().ToString() };
        }
    }
    
    public class Call
    {
        public FieldElement ContractAddress { get; set; }
        public string EntryPoint { get; set; }
        public object[] Calldata { get; set; }
    }
    
    public class Transaction
    {
        public string Hash { get; set; }
        
        public async Task Wait()
        {
            await Task.Delay(500);
        }
    }
    
    public class ContractCall
    {
        public string ContractAddress { get; set; }
        public string EntryPoint { get; set; }
        public object[] Calldata { get; set; }
    }
    
    public class JsonRpcClient
    {
        public JsonRpcClient(string url) { }
    }
    
    public class BurnerManager
    {
        private DojoProvider provider;
        private Account masterAccount;
        
        public BurnerManager(DojoProvider provider, Account master = null)
        {
            this.provider = provider;
            this.masterAccount = master;
        }
        
        public BurnerManager(JsonRpcClient client, Account master)
        {
            this.masterAccount = master;
        }
        
        public async Task<Account> Create()
        {
            await Task.Delay(100);
            var address = new FieldElement("0x" + Guid.NewGuid().ToString("N"));
            return new Account(provider, new SigningKey("dummy"), address);
        }
        
        public async Task<Account> DeployBurner()
        {
            return await Create();
        }
    }
}

namespace Dojo.Torii
{
    // Torii namespace is covered by ToriiClient above
}

namespace Newtonsoft.Json
{
    public static class JsonConvert
    {
        public static T DeserializeObject<T>(string json)
        {
            // Simple stub - Unity has JsonUtility
            return default(T);
        }
    }
}