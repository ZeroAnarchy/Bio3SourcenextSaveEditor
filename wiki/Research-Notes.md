# Research Notes and Contributing

This project started as a proof of concept built from a PC-version hex guide and **one** real Sourcenext save. These notes list what is known, what is guessed, and how to help close the gaps.

## Open questions

| # | Question | What we know | Status |
| ---: | --- | --- | --- |
| 1 | **Is there a checksum?** | The sample loads and saves byte for byte, and the guide mentions "checksum fixing" for the PC save file. Nothing here recalculates a checksum, and an edited save has not been loaded in the game yet | **Needs an in-game test** |
| 2 | **M4A1 attribute** | The guide has the M4A1 as two IDs: `0x0E` manual and `0x0F` auto. In the sample, every M4A1 (`0x0F`) has attribute `0x17`, which the guide does not list. `0x17` is `0x10 + 0x07` (the "infinite, red" value plus bit `0x10`). It is not known which attribute value goes with auto or manual mode, or what bit `0x10` means | Being tested |
| 3 | What is in the header (`0x0000`–`0x01FF`)? | Not parsed. The sample starts `53 43 11 01` ("SC"), which looks like a PlayStation memory-card save header | Unknown |
| 4 | What do the `SaveGameName` values mean? | `0x021B` holds a name id (warehouse, alley…); the sample has `10`. No mapping | Unknown |
| 5 | What are the room/event ids? | `Room` (`0x0250`) works together with `Area` (`0x024E`) and X/Y. The guide says `0x00`–`0x20` mostly work, with crashes and wall-walking possible. No list | Unknown |
| 6 | What unit is the time counter? | `Time` (`0x0200`) is a `UInt32`; setting it to 0 resets the clock. The sample has `0x0007763D` (489,021) | Unknown |
| 7 | What is the block at `0x0530`? | Not an item slot. Looks like `[?, weapon, sidepack, 00]`, a duplicate of `0x0535`/`0x0536`: Jill `01 05 0A 00`, Carlos `00 0F 08 00` | Observation only |
| 8 | Which item attribute values exist besides the ten in `ItemAttribute`? | `0x17` appears on the M4A1 (above). Other weapons and items in the sample only use listed values | Open |

## What has been checked

- Each offset in [[Save Format]] holds a plausible documented value in the sample save.
- Loading then saving the sample gives identical bytes, and every edit changes only its own bytes (`Library.Tests`).
- The item box is **63 slots**: the guide's "bottom end" address `0x0530` is the block in row 7, not a slot.

## What has not been checked

- That the **game accepts** an edited save. This is the most valuable thing anyone can test.
- Every value that the sample cannot show, for example poison `8F`, easy difficulty, or all epilogues.
- Anything on a version of the game other than Sourcenext.

## How to report a finding

An experiment is most useful when someone else can repeat it. Please include:

1. Where the save came from (a game version and how far in), ideally attached.
2. The bytes **before and after**, with offsets (a hex dump of just the changed range is enough).
3. What the game did: loaded fine, crashed, behaved differently. Say where.
4. Whether you changed more than one thing at once.

Open an issue with that, or send a pull request that updates [[Save Format]] and adds a test.

## Contributing code

### Layout

```
Library/Core/SaveBuffer.vb     internal: offsets, validation, every field. The single source of truth
Library/SaveGame.vb            mutable model: thin layer over SaveBuffer
Library/Immutable/             immutable model: thin layer over SaveBuffer
Library/DataTypes/             Item, Inventory and the enums
Library.Tests/                 xUnit tests and the sample save
Bio3SourcenextSaveEditor/      the WPF editor
```

Keep the `Library` project free of UI dependencies. Anything visual goes in the editor project.

### Adding a field

1. Add the offset constant and the property to `SaveBuffer`, with validation if the game cannot handle some values.
2. Expose it in `SaveGame` (mutable) and in `Immutable.SaveGame` (a getter and a `With…` method).
3. Add the edit to `Edits()` in `ImmutableTests.vb`. That test runs it through both models and compares the bytes.
4. Add a test in `SaveGameTests.vb` that checks it changes only its own bytes.
5. Update [[Save Format]].

### Conventions

- Offsets are the PC guide's address minus `0x2000`. Comment the guide source when you add one.
- Null checks use `ArgumentNullException.ThrowIfNull(x, NameOf(x))`. VB does not support `CallerArgumentExpression`, so the name must be passed explicitly.
- Reading is lenient (unknown values load and round trip); writing validates.
- Run `dotnet test Library.Tests` before opening a pull request.

## Maintaining this wiki

The wiki's source is the [`wiki/`](https://github.com/aldirafa/Bio3SourcenextSaveEditor/tree/master/wiki) folder in the repository. A workflow (`.github/workflows/wiki-sync.yml`) copies it to the GitHub wiki whenever `wiki/` changes on `master`.

- **Edit the files in `wiki/`**, not the pages on github.com. The sync mirrors the folder exactly, so edits made in the wiki UI are overwritten, and pages deleted from `wiki/` are deleted from the wiki.
- **One-time setup:** enable *Wikis* in the repository settings and create the first page once in the GitHub UI (any content). That creates the wiki repository the workflow pushes to.
- The workflow can also be started by hand from the *Actions* tab (*Sync wiki*).

## Credits

Offsets and item values: "A guide to Resident Evil 3: Nemesis hex editing" v1.1 by "Shockproof" Jamo Koivisto ([GameFAQs](https://gamefaqs.gamespot.com/pc/431704-resident-evil-3-nemesis/faqs/36465)). Sprites by Ultimecia ([The Spriters Resource](https://www.spriters-resource.com/playstation/resi3/asset/26073/)).
