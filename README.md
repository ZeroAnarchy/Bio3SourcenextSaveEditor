<p align="center">
  <img src="./assets/readme/hero.svg" width="100%" alt="Bio3SourcenextSaveEditor, a save editor and .NET library for Resident Evil 3: Nemesis (Sourcenext) .bio3 files, shown with the real bytes of Jill's first inventory slots decoded: M4A1 auto, Magnum, rocket launcher, herb mix and first aid spray.">
</p>

<p align="center">
  <a href="https://ko-fi.com/Y0F020WAJC"><img src="https://ko-fi.com/img/githubbutton_sm.svg" alt="Support on Ko-fi"></a>
</p>

Edit your **Resident Evil 3: Nemesis (Sourcenext)** saves. One `.bio3` file is one save slot: open it, change the inventory, item box, weapons, difficulty and more, then save. The same code is also a **.NET library**, so you can script edits or build your own tool.

> [!WARNING]
> The editor writes to the save file in place. **Work on a copy** until you trust it.

## What you can edit

| | Editor (WPF) | Library |
| --- | :---: | :---: |
| Jill's and Carlos's inventory and item box: item, ammo, attribute | ✅ | ✅ |
| Equipped weapon, sidepack | ✅ | ✅ |
| Difficulty, unlocked epilogues, number of saves | ✅ | ✅ |
| Player character, Jill's outfit, play area, poison | ✅ | ✅ |
| Health, elapsed time | | ✅ |
| Position (X/Y) and room | | ✅ |
| Unlock all maps and files (including Jill's Diary) | | ✅ |

## What a save looks like

A save is plain bytes at fixed offsets. An inventory slot is four bytes: item, ammo, attribute, and a zero. Health is a 16-bit little-endian number, so `E7 03` is `0x03E7` = 999. The picture above and the one below are decoded from a real Sourcenext save.

<p align="center">
  <img src="./assets/readme/item-slot.svg" width="100%" alt="Left: one inventory slot, 0F FF 17 00, decoded as item ID 0F (M4A1 auto), 255 ammo, attribute 17 and a zero byte. Right: health bytes E7 03 read as 0x03E7, which is 999, and WithHealth(200) writing C8 00.">
</p>

The offsets come from the PC-version hex editing guide by Shockproof JAMO, **minus `0x2000`**: the original `BU00.SAV` holds 15 slots behind a 0x2000-byte table of contents, while a Sourcenext `.bio3` holds a single slot with none. The full map is on the [Save Format](https://github.com/aldirafa/Bio3SourcenextSaveEditor/wiki/Save-Format) wiki page.

## How it works

<p align="center">
  <img src="./assets/readme/architecture.svg" width="100%" alt="A save.bio3 file is read by an internal SaveBuffer class that owns the offsets and validation. Two thin public models sit on top: the mutable Library.SaveGame, used by the WPF editor, and Library.Immutable.SaveGame. VB, C# and F# code can use either.">
</p>

- **`SaveBuffer`** (internal) is the only place that knows the save layout. A fix there applies to both models.
- **`Library`** is the mutable model: set properties, call `Save()`.
- **`Library.Immutable`** is the same data with `With…` methods that return a new save, which suits F#, functional code and undo/redo. Both give **byte-identical results** for the same edits, and the tests check that.

## Quick start

### Run the editor (Windows)

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). The editor uses WPF, so it only runs on Windows.

```bash
git clone https://github.com/aldirafa/Bio3SourcenextSaveEditor.git
cd Bio3SourcenextSaveEditor
dotnet run --project Bio3SourcenextSaveEditor
```

Click **Load Save File**, pick a `.bio3`, edit, then **Save Changes**. Click any item in an inventory to change its ID, ammo and attribute.

### Use the library

The library is not on NuGet yet. Reference `Library/Library.vbproj` from your project. It targets `net10.0` and has no UI dependencies.

**Mutable** (VB.NET): inventories are copies, so assign them back.

```vbnet
Dim save As New Library.SaveGame("save.bio3")
save.Health = 200

Dim inv = save.JillsInventory      ' a copy
inv.SetItem(1, ItemID.Handgun, 15, ItemAttribute.AmmoDisplayGreen)
save.JillsInventory = inv          ' assign it back to apply the change
save.Save()
```

**Immutable** (C#): `save` never changes, `edited` is a new save.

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

<details>
<summary>The same in F#</summary>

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

</details>

More examples, validation rules and conversions between the two models are in the [Library API guide](https://github.com/aldirafa/Bio3SourcenextSaveEditor/wiki/Library-API).

## Status

- ✅ Offsets were checked against **one real Sourcenext save**, and loading then saving it gives the **same bytes**. Every edit is covered by [tests](./Library.Tests).
- ⚠️ **Not yet confirmed in the game:** that edited saves load, and whether the save has a checksum.
- ⚠️ Still being researched: the save-name and room/event values, the unit of the time counter, and attribute values the guide does not list (for example the M4A1 uses `0x17`). See [Research Notes](https://github.com/aldirafa/Bio3SourcenextSaveEditor/wiki/Research-Notes).
- The library validates what it can: negative health and item IDs above `0x85` (which crash the game) are rejected.

## Documentation

The [wiki](https://github.com/aldirafa/Bio3SourcenextSaveEditor/wiki) has the details:
[Getting Started](https://github.com/aldirafa/Bio3SourcenextSaveEditor/wiki/Getting-Started) ·
[Save Format](https://github.com/aldirafa/Bio3SourcenextSaveEditor/wiki/Save-Format) ·
[Library API](https://github.com/aldirafa/Bio3SourcenextSaveEditor/wiki/Library-API) ·
[Research Notes and Contributing](https://github.com/aldirafa/Bio3SourcenextSaveEditor/wiki/Research-Notes).
Its source lives in [`wiki/`](./wiki) and is synced automatically, so propose wiki changes as pull requests.

Run the tests with `dotnet test Library.Tests`. Found something odd in a save? Open an issue with the steps and, if you can, a before/after of the bytes.

## Credits

- Save offsets and item values: **"A guide to Resident Evil 3: Nemesis hex editing"** (v1.1) by **"Shockproof" Jamo Koivisto**, on [GameFAQs](https://gamefaqs.gamespot.com/pc/431704-resident-evil-3-nemesis/faqs/36465). The guide is not redistributed here.
- Inventory sprites: *Resident Evil 3: Nemesis* (PlayStation), ripped by Ultimecia, via [The Spriters Resource](https://www.spriters-resource.com/playstation/resi3/asset/26073/).
- *Resident Evil* is a trademark of Capcom. This is an unofficial fan tool.

## License

[MIT](./LICENSE.txt)
