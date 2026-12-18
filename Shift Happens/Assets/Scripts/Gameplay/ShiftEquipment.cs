using System;
using System.Collections.Generic;
using System.Linq;

public enum Supply
{
    None, Paper, Toner, NetworkCable, PowerCable, Keyboard, Mouse, ToolKit, NetworkTester,
    AdvancedKit, BetterComputer, ExtraMonitor, LargerStorage, Phone, RemoteSoftware, SecuritySoftware, Monitoring
}

public enum ShopCategory { Forbruksvarer, Verktøy, Kontorutstyr, Programvare, Sikkerhet }

[Serializable]
public sealed class ShiftStockEntry
{
    public string Item;
    public int Count;
}

[Serializable]
public sealed class ShiftEquipmentSave
{
    public int Balance;
    public ShiftStockEntry[] Stock;
    public ShiftStockEntry[] Slots;
    public string[] Upgrades;
}

public sealed class SupplyProduct
{
    public Supply Item { get; }
    public string Name { get; }
    public string Description { get; }
    public int Price { get; }
    public bool Permanent { get; }
    public int StartingStock { get; }
    public int Level { get; }
    public bool Installed { get; }
    public ShopCategory Category { get; }

    public SupplyProduct(Supply item, string name, string description, int price, int startingStock = 1,
        bool permanent = false, int level = 1, ShopCategory? category = null, bool installed = false)
    {
        Item = item;
        Name = name;
        Description = description;
        Price = price;
        StartingStock = startingStock;
        Permanent = permanent;
        Level = level;
        Installed = installed;
        Category = category ?? (permanent ? ShopCategory.Verktøy : ShopCategory.Forbruksvarer);
    }
}

public sealed class ShiftEquipment
{
    public const int SlotCount = 4;
    public const int StandardCapacity = 30;
    public const int ExpandedCapacity = 100;
    public const float AdvancedToolBonus = 0.50f;
    public const float ComputerBonus = 0.40f;

    public static IReadOnlyList<SupplyProduct> Products { get; } = Array.AsReadOnly(new[]
    {
        new SupplyProduct(Supply.Paper, "Printerpapir", "Fyll en tom papirskuff.", 25, 2),
        new SupplyProduct(Supply.Toner, "Tonerkassett", "Bytt en tom tonerkassett.", 80),
        new SupplyProduct(Supply.NetworkCable, "Nettverkskabel", "Erstatt en defekt kabel.", 40, 2),
        new SupplyProduct(Supply.PowerCable, "Strømkabel", "Monter manglende strømledning.", 35, 2),
        new SupplyProduct(Supply.Keyboard, "Tastatur", "Bytt defekt tastatur eller klargjør ny PC.", 100),
        new SupplyProduct(Supply.Mouse, "Mus", "Bytt defekt mus eller klargjør ny PC.", 75),
        new SupplyProduct(Supply.ToolKit, "Verktøysett", "Gjør fysiske reparasjoner raskere når verktøyet er hentet.", 450, 0, true),
        new SupplyProduct(Supply.NetworkTester, "Nettverkstester", "Gir et ekstra feilsøkingsspor på riktig nettverksutstyr.", 750, 0, true),
        new SupplyProduct(Supply.AdvancedKit, "Avansert verktøysett", "Halverer fysisk reparasjonstid når settet er hentet.", 900, 0, true, 2),
        Upgrade(Supply.BetterComputer, "Bedre arbeids-PC", "40 % kortere digital ventetid fra arbeids-PC-en.", 1500, 2, ShopCategory.Kontorutstyr),
        Upgrade(Supply.ExtraMonitor, "Ekstra skjerm", "Viser neste steg og sikkerhetsvarsler på PC-en.", 1200, 2, ShopCategory.Kontorutstyr),
        Upgrade(Supply.LargerStorage, "Større lager", "Øker lageret til 100 forbruksenheter.", 2000, 3, ShopCategory.Kontorutstyr),
        Upgrade(Supply.Phone, "Mobiltelefon", "Åpne klokka og ta tickets med T.", 2500, 3, ShopCategory.Kontorutstyr),
        Upgrade(Supply.RemoteSoftware, "Fjernstyringsprogram", "Gir tilgang til lokale PC-er fra kontoret.", 4000, 4, ShopCategory.Programvare),
        Upgrade(Supply.SecuritySoftware, "Sikkerhetsprogram", "Gjør første sjekk for lokale sikkerhetshendelser.", 5000, 5, ShopCategory.Sikkerhet),
        Upgrade(Supply.Monitoring, "Overvåkingssystem", "Viser fire kamerabilder i Overvåking.", 7500, 5, ShopCategory.Sikkerhet)
    });

    private static SupplyProduct Upgrade(Supply item, string name, string description, int price, int level, ShopCategory category)
        => new SupplyProduct(item, name, description, price, 0, true, level, category, true);

    private readonly Dictionary<Supply, int> stock = new Dictionary<Supply, int>();
    private readonly Supply[] slots = new Supply[SlotCount];
    private readonly int[] quantities = new int[SlotCount];
    private readonly HashSet<Supply> installed = new HashSet<Supply>();
    public int Balance { get; private set; }
    public int Capacity => Owns(Supply.LargerStorage) ? ExpandedCapacity : StandardCapacity;
    public int Stored => Products.Where(product => !product.Permanent).Sum(product => AtStorage(product.Item));
    public long Reserved => Products.Where(product => !product.Permanent).Sum(product => (long)Carried(product.Item));
    public event Action Changed;
    public event Action<int> Purchased;

    public ShiftEquipment(int startingBalance)
    {
        Balance = Math.Max(0, startingBalance);
        foreach (SupplyProduct product in Products.Where(product => !product.Installed)) stock[product.Item] = product.StartingStock;
    }

    public int AtStorage(Supply item) => stock.TryGetValue(item, out int count) ? count : 0;
    public Supply ItemAt(int slot) => slots[slot];
    public int Carried(Supply item)
    {
        int slot = FindItemSlot(item);
        return slot < 0 ? 0 : quantities[slot];
    }

    public bool CanTake(Supply item) => AtStorage(item) > 0 && FindSpace(item) >= 0;
    public bool CanAfford(int price) => price >= 0 && Balance >= price;
    public bool HasAccess(Supply item) => item == Supply.None || Carried(item) > 0 || AtStorage(item) > 0;
    public bool Owns(Supply item) => installed.Contains(item) || (Find(item)?.Permanent == true && HasAccess(item));

    public static SupplyProduct Find(Supply item)
    {
        foreach (SupplyProduct product in Products)
        {
            if (product.Item == item) return product;
        }
        return null;
    }

    public bool Credit(int amount)
    {
        if (amount <= 0 || amount > int.MaxValue - Balance) return false;
        Balance += amount;
        Changed?.Invoke();
        return true;
    }

    public bool TryBuy(Supply item, out string result, int level = 1)
    {
        SupplyProduct product = Find(item);
        if (product == null)
        {
            result = "Produktet finnes ikke.";
            return false;
        }
        if (level < product.Level)
        {
            result = "Krever nivå " + product.Level + ".";
            return false;
        }
        if (product.Permanent && Owns(item))
        {
            result = "Oppgraderingen er allerede kjøpt.";
            return false;
        }
        if (!CanAfford(product.Price)) { result = "Du har for lite penger."; return false; }
        // Deler i hurtigfeltet beholder returplass, også når lageret fylles ved kjøp.
        if (!product.Permanent && Stored + Reserved >= Capacity) { result = "Lageret er fullt, inkludert returplass."; return false; }

        // Kjøp og levering skjer samlet, slik at lageret og saldoen alltid stemmer.
        Balance -= product.Price;
        if (product.Installed) installed.Add(item);
        else stock[item] = AtStorage(item) + 1;
        result = product.Name + (product.Installed ? " er klar til bruk." : " er levert til utstyrslageret.");
        Purchased?.Invoke(product.Price);
        Changed?.Invoke();
        return true;
    }

    public bool TryTake(Supply item)
    {
        if (AtStorage(item) == 0) return false;
        int slot = FindSpace(item);
        if (slot < 0) return false;
        stock[item] = AtStorage(item) - 1;
        PutInSlot(slot, item);
        return true;
    }

    public bool TryStoreStack(Supply item)
    {
        int slot = FindItemSlot(item);
        if (slot < 0 || quantities[slot] > int.MaxValue - AtStorage(item)) return false;
        stock[item] = AtStorage(item) + quantities[slot];
        slots[slot] = Supply.None;
        quantities[slot] = 0;
        Changed?.Invoke();
        return true;
    }

    internal bool TryConsume(Supply item)
    {
        if (item == Supply.None) return true;
        int slot = FindItemSlot(item);
        if (slot < 0 || Find(item).Permanent) return false;
        if (--quantities[slot] == 0) slots[slot] = Supply.None;
        Changed?.Invoke();
        return true;
    }

    internal void AddTestSupply(Supply item)
    {
        SupplyProduct product = Find(item);
        if (product == null || product.Installed || product.Permanent && Owns(item)
            || !product.Permanent && Stored + Reserved >= Capacity) return;
        int slot = FindSpace(item);
        if (slot >= 0) PutInSlot(slot, item);
    }

    internal void GrantTestUpgrade(Supply item)
    {
        SupplyProduct product = Find(item);
        if (product?.Permanent != true || Owns(item)) return;
        if (product.Installed) installed.Add(item);
        else stock[item] = 1;
        Changed?.Invoke();
    }

    public ShiftEquipmentSave Capture() => new ShiftEquipmentSave
    {
        Balance = Balance,
        Stock = stock.Select(entry => new ShiftStockEntry { Item = entry.Key.ToString(), Count = entry.Value }).ToArray(),
        Slots = slots.Select((item, i) => new ShiftStockEntry { Item = item.ToString(), Count = quantities[i] }).ToArray(),
        Upgrades = installed.Select(item => item.ToString()).ToArray()
    };

    public static ShiftEquipment Restore(ShiftEquipmentSave state)
    {
        if (state == null || state.Balance < 0 || state.Stock == null || state.Slots?.Length != SlotCount || state.Upgrades == null) return null;
        var equipment = new ShiftEquipment(state.Balance);
        equipment.stock.Clear();
        foreach (string id in state.Upgrades)
        {
            if (!TryItem(id, out Supply item) || Find(item)?.Installed != true || !equipment.installed.Add(item)) return null;
        }
        foreach (ShiftStockEntry entry in state.Stock)
        {
            if (!ReadEntry(entry, out Supply item) || item == Supply.None || equipment.stock.ContainsKey(item)) return null;
            equipment.stock.Add(item, entry.Count);
        }
        var held = new HashSet<Supply>();
        for (int i = 0; i < SlotCount; i++)
        {
            ShiftStockEntry entry = state.Slots[i];
            if (!ReadEntry(entry, out Supply item) || (item == Supply.None) != (entry.Count == 0)
                || item != Supply.None && !held.Add(item) || Find(item)?.Permanent == true && equipment.AtStorage(item) > 0) return null;
            equipment.slots[i] = item;
            equipment.quantities[i] = entry.Count;
        }
        long stored = Products.Where(product => !product.Permanent).Sum(product => (long)equipment.AtStorage(product.Item));
        return stored + equipment.Reserved <= equipment.Capacity ? equipment : null;
    }

    private static bool TryItem(string id, out Supply item) => Enum.TryParse(id, out item) && id == item.ToString();

    private static bool ReadEntry(ShiftStockEntry entry, out Supply item)
    {
        item = Supply.None;
        if (entry == null || entry.Count < 0 || !TryItem(entry.Item, out item)) return false;
        if (item == Supply.None) return entry.Count == 0;
        SupplyProduct product = Find(item);
        return product != null && !product.Installed && (!product.Permanent || entry.Count <= 1);
    }

    private int FindItemSlot(Supply item) => item == Supply.None ? -1 : Array.IndexOf(slots, item);

    private int FindSpace(Supply item)
    {
        // Like deler stables, og tømming flytter ikke de andre plassene.
        int slot = FindItemSlot(item);
        if (slot >= 0) return quantities[slot] < int.MaxValue ? slot : -1;
        return Array.IndexOf(slots, Supply.None);
    }

    private void PutInSlot(int slot, Supply item)
    {
        slots[slot] = item;
        quantities[slot]++;
        Changed?.Invoke();
    }
}
