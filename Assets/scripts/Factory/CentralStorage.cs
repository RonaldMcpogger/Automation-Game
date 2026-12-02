using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// A physical access terminal for the shared Central Storage network.
/// Multiple instances may be placed; none owns a separate inventory.
/// </summary>
public class CentralStorage : ConveyorReceiver
{
    [Header("Display")]
    public TextMesh counterLabel;
    public TMP_Text tmpLabel;

    private CentralStorageManager Network => CentralStorageManager.EnsureInstance();

    // Compatibility facade for the existing UI and interaction code.
    public int totalCapacity => Network.totalCapacity;
    public int TotalStoredCount => Network.TotalStoredCount;
    public event Action Changed
    {
        add => Network.Changed += value;
        remove => Network.Changed -= value;
    }

    private void Awake()
    {
        EnsureInteractable();
        Network.Changed += UpdateDisplay;
    }

    private void Start()
    {
        EnsureVisualDisplay();
        UpdateDisplay();
    }

    private void OnDestroy()
    {
        if (CentralStorageManager.Instance != null)
            CentralStorageManager.Instance.Changed -= UpdateDisplay;
    }

    public void EnsureInteractable()
    {
        if (GetComponent<CentralStorageInteractable>() != null)
            return;

        var interactable = gameObject.AddComponent<CentralStorageInteractable>();
        interactable.storage = this;
    }

    private void EnsureVisualDisplay()
    {
        if (counterLabel != null || tmpLabel != null)
            return;

        counterLabel = GetComponentInChildren<TextMesh>();
        if (counterLabel != null)
            return;

        var labelObject = new GameObject("Storage Counter Label");
        labelObject.transform.SetParent(transform, false);
        labelObject.transform.localPosition = new Vector3(0f, 2.6f, 0f);
        counterLabel = labelObject.AddComponent<TextMesh>();
        counterLabel.fontSize = 28;
        counterLabel.characterSize = 0.08f;
        counterLabel.anchor = TextAnchor.MiddleCenter;
        counterLabel.alignment = TextAlignment.Center;
        counterLabel.color = new Color(0.3f, 0.9f, 1f, 1f);
    }

    public int GetItemCount(Resource resource) => Network.GetItemCount(resource);
    public bool HasItem(Resource resource, int amount = 1) => Network.HasItem(resource, amount);
    public bool TryDeposit(Resource resource, int amount = 1) => Network.TryDeposit(resource, amount);
    public bool TryWithdraw(Resource resource, int amount = 1) => Network.TryWithdraw(resource, amount);
    public bool TryRemove(Resource resource, int amount = 1) => Network.TryRemove(resource, amount);
    public IReadOnlyDictionary<Resource, int> GetAllStored() => Network.GetAllStored();
    public int DepositFromInventory(Inventory inventory, Resource resource, int amount) => Network.DepositFromInventory(inventory, resource, amount);
    public int WithdrawToInventory(Inventory inventory, Resource resource, int amount) => Network.WithdrawToInventory(inventory, resource, amount);
    public int DepositAllFromInventory(Inventory inventory) => Network.DepositAllFromInventory(inventory);

    public override bool TryReceive(Rigidbody body)
    {
        if (!isActiveAndEnabled || body == null || !body.TryGetComponent<FactoryItem>(out var item))
            return false;

        Resource resource = item.itemData;
        if (resource == null && item.material == FactoryItem.MaterialKind.IronIngot)
        {
            var smelterData = Resources.Load<FactoryData>("FactoryData/Smelter");
            resource = smelterData != null ? smelterData.outputItem : null;
        }

        if (resource == null || !Network.TryDeposit(resource))
            return false;

        body.gameObject.SetActive(false);
        Destroy(body.gameObject);
        return true;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryReceive(other.attachedRigidbody);
    }

    public void UpdateDisplay()
    {
        var network = Network;
        var text = new StringBuilder();
        text.AppendLine("=== CENTRAL STORAGE ===");
        if (network.TotalStoredCount == 0)
        {
            text.AppendLine("(Storage Empty)");
            text.AppendLine("Conveyors & Chutes feed here");
        }
        else
        {
            foreach (var entry in network.GetAllStored())
            {
                string name = entry.Key != null ? entry.Key.DisplayName : "Unknown";
                text.AppendLine($"• {name}: {entry.Value}");
            }
            text.AppendLine($"Total: {network.TotalStoredCount} / {network.totalCapacity}");
        }

        string value = text.ToString().TrimEnd();
        if (counterLabel != null) counterLabel.text = value;
        if (tmpLabel != null) tmpLabel.text = value;
    }
}

/// <summary>Opens the shared-storage UI at the terminal the player is using.</summary>
public class CentralStorageInteractable : FactoryInteractable
{
    public CentralStorage storage;

    private void Awake()
    {
        if (storage == null)
            storage = GetComponent<CentralStorage>();
    }

    public override string GetPrompt(FactoryPlayer player)
    {
        if (storage == null) storage = GetComponent<CentralStorage>();
        if (storage == null) return string.Empty;

        return storage.TotalStoredCount <= 0
            ? $"Press [{{key}}] to open Central Storage (Empty | Cap {storage.totalCapacity})"
            : $"Press [{{key}}] to manage Central Storage ({storage.TotalStoredCount} / {storage.totalCapacity})";
    }

    public override void Interact(FactoryPlayer player)
    {
        if (storage == null) storage = GetComponent<CentralStorage>();
        if (storage != null)
            CentralStorageUI.EnsureInstance().Open(storage, player);
    }
}
