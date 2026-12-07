# Library API

`Library` is the data model behind the editor. It has no UI dependencies and targets `net10.0`. It is not on NuGet yet: add a project reference to `Library/Library.vbproj`.

It has **two models with the same behaviour**. Pick the style that fits your code:

| | `Library` (mutable) | `Library.Immutable` |
| --- | --- | --- |
| Style | Set properties, then `Save()` | Every `With…` returns a **new** object |
| Inventories | Get a copy, change it, assign it back | `save.WithJillsInventory(inv => inv.WithItem(…))` |
| Good for | Simple scripts, the WPF editor | F#/functional code, undo/redo (keep the old version), testing |
| Type names | `SaveGame`, `Inventory` | `SaveGame`, `Inventory` (same names, other namespace) |

Both sit on one internal class, `SaveBuffer`, which is the only place that knows the offsets and validation. The tests run every edit through both models and compare the bytes.

> **Name clash:** both namespaces have a `SaveGame` and an `Inventory`. Import one namespace, or alias the other (`using ImmutableSave = Library.Immutable.SaveGame;`).

## Mutable model

### VB.NET

```vbnet
Imports Library

Dim save As New SaveGame("save.bio3")
save.Health = 200
save.Poisoned = False

Dim inv = save.JillsInventory          ' a detached copy
inv.SetItem(1, ItemID.Handgun, 15, ItemAttribute.AmmoDisplayGreen)
save.JillsInventory = inv              ' assign it back to apply the change

save.Save()
```

### C#

```csharp
using Library;

var save = new SaveGame("save.bio3");
save.Health = 200;
save.Poisoned = false;

var inv = save.JillsInventory;          // a detached copy
inv.SetItem(1, ItemID.Handgun, 15, ItemAttribute.AmmoDisplayGreen);
save.JillsInventory = inv;              // assign it back to apply the change

save.Save();
```

`JillsInventory`, `JillsItemBox`, `CarlosInventory` and `CarlosItemBox` all **return copies**. Changing the copy does nothing until you assign it back.

## Immutable model

`save` is never changed. `edited` is a new save, and `save` stays valid (handy for undo).

### VB.NET

```vbnet
Imports Library
Imports ImmutableSave = Library.Immutable.SaveGame

Dim save As New ImmutableSave("save.bio3")
Dim edited = save _
    .WithHealth(200) _
    .WithPoisoned(False) _
    .WithJillsInventory(Function(inv) inv.WithItem(1, ItemID.Handgun, 15, ItemAttribute.AmmoDisplayGreen))
edited.Save()
```

### C#

```csharp
using Library;
using ImmutableSave = Library.Immutable.SaveGame;

var save = new ImmutableSave("save.bio3");
var edited = save
    .WithHealth(200)
    .WithPoisoned(false)
    .WithJillsInventory(inv => inv.WithItem(1, ItemID.Handgun, 15, ItemAttribute.AmmoDisplayGreen));
edited.Save();
```

### F#

```fsharp
open Library
open Library.Immutable

let edited =
    SaveGame("save.bio3")
        .WithHealth(200s)
        .WithPoisoned(false)
        .WithJillsInventory(fun inv ->
            inv.WithItem(1, ItemID.Handgun, 15uy, ItemAttribute.AmmoDisplayGreen))

edited.Save()
```

F# needs literal suffixes where the .NET type is a `short` (`200s`) or `byte` (`15uy`).

### What `Library.Immutable` offers

- **`SaveGame`**: every property has a read-only getter and a `With…` method (`WithHealth`, `WithOutfit`, `WithJillsWeapon`, …), plus `WithXYCoordinates(x, y)`, `WithAllMapsUnlocked()`, `WithAllFilesUnlocked(jillsDiary)`, and `WithFile(file)`.
- **`Inventory`**: `inv(i)` / `inv[i]` to read, `Items` (a read-only copy), `WithItem(index, item)`, `WithItem(index, id, ammo, attribute)`, `WithItem(index, update)`, `WithoutItem(index)` and `WithItems(items)`.
- **Equality by value**: two saves (or inventories) with the same bytes are equal. The file is not compared.
- `Save()` writes the file but does not change the object.

`Item` is a value type with `WithID`, `WithAmmo` and `WithAttribute`, which return a modified copy:

```csharp
var better = item.WithAmmo(30).WithAttribute(ItemAttribute.AmmoDisplayInfiniteGreen);
```

## Converting between the models

```csharp
using ImmutableSave = Library.Immutable.SaveGame;
using ImmutableInventory = Library.Immutable.Inventory;

var mutable  = immutableSave.ToMutable();                 // same data and file
var immutable = ImmutableSave.FromMutable(mutable);       // a snapshot: later changes to `mutable` do not affect it

var invCopy = ImmutableInventory.FromMutable(mutable.JillsInventory);
var back    = invCopy.ToMutable();
```

## Reading data

```csharp
var save = new SaveGame("save.bio3");
Console.WriteLine($"{save.Health} HP, {save.Area}, {save.Character}");

foreach (var item in save.JillsInventory.GetItems())
{
    if (item.ID == ItemID.Empty) continue;
    Console.WriteLine($"{item.ID} x{item.Ammo} ({item.Attribute})");
}
```

## Rules the library enforces

| Situation | What happens |
| --- | --- |
| Data shorter than `SaveGame.MinimumDataLength` (2,261 bytes) | `InvalidDataException` when loading |
| Health below 0 | `ArgumentOutOfRangeException` (the game treats it as dead) |
| `EpiloguesUnlocked` above 8 | `ArgumentOutOfRangeException` |
| Writing an inventory of the wrong size (10 slots for an inventory, 63 for an item box) | `ArgumentException` |
| Writing an item ID above `0x85` | `ArgumentException` (the game crashes on these) |
| A `null` argument | `ArgumentNullException` with the parameter name set |

Reading is lenient: unknown item IDs and attribute values load and are preserved byte for byte, including a non-zero fourth byte in an item.

The mutable model throws from the setter and the immutable model throws from the `With…` call.

## Helpers for UIs

- `Utils.GetAllItems()`, `GetAllAttributes()`, `GetAllJillOutfit()`, `GetAllPlayArea()` and `GetAllPlayerCharacter()` return dictionaries of enum value to display text, for combo boxes.
- `ItemImage.ItemIDToImageIndex(itemID)` gives the index of an item in the sprite atlas, and `ItemImage.OpenItemAtlasStream()` opens the embedded atlas PNG as a `Stream`, so any UI toolkit can build its own image from it.

```vbnet
Dim s = Library.ItemImage.OpenItemAtlasStream()
If s IsNot Nothing Then
    Dim bmp As New System.Windows.Media.Imaging.BitmapImage()
    bmp.BeginInit()
    bmp.StreamSource = s
    bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad
    bmp.EndInit()
End If
```

## See also

[[Save Format]] for what each property reads and writes, and [[Getting Started]] for building the project.
