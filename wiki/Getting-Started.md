# Getting Started

## What you need

- The [.NET 10 SDK](https://dotnet.microsoft.com/download).
- **Windows** to run the editor (it uses WPF). The library and the tests run anywhere .NET 10 does.
- A Sourcenext `.bio3` save. **Make a copy first**: the editor overwrites the file you load.

## Build and run

```bash
git clone https://github.com/aldirafa/Bio3SourcenextSaveEditor.git
cd Bio3SourcenextSaveEditor
dotnet run --project Bio3SourcenextSaveEditor
```

You can also open `Bio3SourcenextSaveEditor.slnx` in a Visual Studio version that supports `.slnx` and press `F5`.

## Edit a save

1. Click **Load Save File** and pick your copy of the `.bio3` file.
2. Open the sections:
   - **Save Data Variables**: difficulty, unlocked epilogues, number of saves, play area, player character, Jill's outfit, equipped weapons, sidepacks and poison.
   - **Jill's Inventory**, **Jill's Item Box**, **Carlos's Inventory**, **Carlos's Item Box**.
3. Click an item to change its **item**, **ammo/quantity** and **attribute**.
4. Click **Save Changes**.

Some things to know:

- To change **Jill's outfit**, use *Jill's Outfit*, and keep *Player Character* on a Jill option. The outfit value overrides the character value.
- *Unlocked epilogues* goes up to 8, but you still have to finish the game once.
- Inventory slots 9 and 10 only work when the **sidepack** is enabled.
- Health, elapsed time, position, room and the "unlock all maps/files" shortcuts are available in the [[Library API]] but not in the editor yet.

## Run the tests

```bash
dotnet test Library.Tests
```

The tests load a real save (`Library.Tests/TestData/sample.bio3`), check what each field reads, and check that loading then saving gives the same bytes.

## Troubleshooting

| Problem | What to check |
| --- | --- |
| Item images do not show | The atlas `Library/ItemImages/26073.png` must be an `EmbeddedResource` in `Library.vbproj`. |
| Edits made in code are not saved | Inventories are **copies**: assign the changed inventory back (`save.JillsInventory = inv`). See [[Library API]]. |
| `InvalidDataException` on load | The file is shorter than the 2,261 bytes needed to hold every field. It is probably not a Sourcenext save. |
| The game crashes on the inventory | An item ID above `0x85` was written. The library refuses to write these, so check any other tool that touched the file. |
| The editor will not start on Linux or macOS | It is WPF, which is Windows only. Use the library from code instead. |
