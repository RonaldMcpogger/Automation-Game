using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Owns the single shared inventory used by every Central Storage terminal.
/// This object is data-only: it is not a conveyor receiver or an interactable building.
/// </summary>
public class CentralStorageManager : MonoBehaviour
{
    public static CentralStorageManager Instance { get; private set; }

    [Header("Capacity")]
    [Tooltip("Maximum total items held by the shared Central Storage network.")]
    [Min(10)] public int totalCapacity = 9999;

    private readonly Dictionary<Resource, int> storedItems = new();
    public event Action Changed;

    public int TotalStoredCount
    {
        get
        {
            int sum = 0;
            foreach (var entry in storedItems)
                sum += entry.Value;
            return sum;
        }
    }

    public static CentralStorageManager EnsureInstance()
    {
        if (Instance != null)
            return Instance;

        var existing = FindAnyObjectByType<CentralStorageManager>();
        if (existing != null)
            return existing;

        return new GameObject("Central Storage Manager").AddComponent<CentralStorageManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public int GetItemCount(Resource resource)
    {
        return resource != null && storedItems.TryGetValue(resource, out int count) ? count : 0;
    }

    public bool HasItem(Resource resource, int amount = 1)
    {
        return resource == null || amount <= 0 || GetItemCount(resource) >= amount;
    }

    public bool TryDeposit(Resource resource, int amount = 1)
    {
        if (resource == null || amount <= 0 || TotalStoredCount + amount > totalCapacity)
            return false;

        storedItems.TryGetValue(resource, out int count);
        storedItems[resource] = count + amount;
        Changed?.Invoke();
        return true;
    }

    public bool TryWithdraw(Resource resource, int amount = 1) => TryRemove(resource, amount);

    public bool TryRemove(Resource resource, int amount = 1)
    {
        if (resource == null || amount <= 0)
            return true;
        if (!storedItems.TryGetValue(resource, out int count) || count < amount)
            return false;

        count -= amount;
        if (count == 0) storedItems.Remove(resource);
        else storedItems[resource] = count;
        Changed?.Invoke();
        return true;
    }

    public IReadOnlyDictionary<Resource, int> GetAllStored() => storedItems;

    public int DepositFromInventory(Inventory inventory, Resource resource, int requestedAmount)
    {
        if (inventory == null || resource == null || requestedAmount <= 0)
            return 0;

        int space = Mathf.Max(0, totalCapacity - TotalStoredCount);
        int amount = Mathf.Min(requestedAmount, inventory.GetItemCount(resource), space);
        if (amount <= 0 || !inventory.TryRemove(resource, amount))
            return 0;
        if (TryDeposit(resource, amount))
            return amount;

        inventory.TryAdd(resource, amount);
        return 0;
    }

    public int WithdrawToInventory(Inventory inventory, Resource resource, int requestedAmount)
    {
        if (inventory == null || resource == null || requestedAmount <= 0)
            return 0;

        int amount = Mathf.Min(requestedAmount, GetItemCount(resource), inventory.GetAvailableRoom(resource));
        if (amount <= 0 || !TryRemove(resource, amount))
            return 0;
        if (inventory.TryAdd(resource, amount))
            return amount;

        TryDeposit(resource, amount);
        return 0;
    }

    public int DepositAllFromInventory(Inventory inventory)
    {
        if (inventory == null)
            return 0;

        int moved = 0;
        foreach (var entry in inventory.GetAllItemCounts())
        {
            if (TotalStoredCount >= totalCapacity)
                break;
            moved += DepositFromInventory(inventory, entry.Key, entry.Value);
        }
        return moved;
    }
}
