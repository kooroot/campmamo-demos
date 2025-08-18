using System;
using System.Threading.Tasks;
using UnityEngine;
using Dojo;
using Dojo.Starknet;
using Dojo.Torii;

namespace TexasHoldem
{
    public class WorldManager : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private string worldAddress = "0x047d8818083ce65727ab2cb8f2ee8ad740e914ebb5779a84042f61248d279ea0";
        [SerializeField] private string nodeUrl = "http://localhost:5050";
        [SerializeField] private string toriiUrl = "http://localhost:8080";
        [SerializeField] private string masterPrivateKey;
        [SerializeField] private string masterAddress;
        
        private DojoProvider provider;
        private ToriiClient toriiClient;
        private Account account;
        
        public DojoProvider Provider => provider;
        public ToriiClient ToriiClient => toriiClient;
        public Account Account => account;
        public string WorldAddress => worldAddress;
        
        private async void Start()
        {
            await Initialize();
        }
        
        public async Task Initialize()
        {
            try
            {
                Debug.Log($"Initializing World Manager...");
                Debug.Log($"World Address: {worldAddress}");
                Debug.Log($"Node URL: {nodeUrl}");
                Debug.Log($"Torii URL: {toriiUrl}");
                
                // Initialize provider
                provider = new DojoProvider(nodeUrl, worldAddress);
                
                // Initialize Torii client
                toriiClient = new ToriiClient(toriiUrl, worldAddress);
                await toriiClient.Connect();
                
                // Initialize account
                if (!string.IsNullOrEmpty(masterPrivateKey))
                {
                    account = new Account(
                        provider,
                        new SigningKey(masterPrivateKey),
                        new FieldElement(masterAddress)
                    );
                    Debug.Log($"Account initialized: {account.Address}");
                }
                else
                {
                    Debug.LogWarning("No master account configured, using burner account");
                    account = await CreateBurnerAccount();
                }
                
                Debug.Log("World Manager initialized successfully!");
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to initialize World Manager: {e.Message}");
                throw;
            }
        }
        
        private async Task<Account> CreateBurnerAccount()
        {
            // Create a new burner account
            var burner = new BurnerManager(provider);
            var burnerAccount = await burner.Create();
            
            Debug.Log($"Burner account created: {burnerAccount.Address}");
            
            // Fund the burner account (in local environment)
            // This would be handled differently in production
            
            return burnerAccount;
        }
        
        public async Task<Transaction> Execute(string contractAddress, string entrypoint, params object[] calldata)
        {
            if (account == null)
            {
                throw new Exception("Account not initialized");
            }
            
            var call = new Call
            {
                ContractAddress = new FieldElement(contractAddress),
                EntryPoint = entrypoint,
                Calldata = calldata
            };
            
            return await account.Execute(call);
        }
        
        public void SetWorldAddress(string address)
        {
            worldAddress = address;
            PlayerPrefs.SetString("WorldAddress", address);
        }
        
        public void SetAccount(string privateKey, string address)
        {
            masterPrivateKey = privateKey;
            masterAddress = address;
            PlayerPrefs.SetString("MasterPrivateKey", privateKey);
            PlayerPrefs.SetString("MasterAddress", address);
        }
        
        private void OnDestroy()
        {
            toriiClient?.Disconnect();
        }
    }
}