# Bio3SourcenextSaveEditor wiki

A save editor and .NET library for **Resident Evil 3: Nemesis (Sourcenext)** `.bio3` saves. One `.bio3` file is one save slot: inventory, item box, weapons, difficulty, health and more can be edited from a WPF app or from your own code.

> [!WARNING]
> The editor writes to the save file in place. **Work on a copy** of your save.

## Where to go

| You want to… | Read |
| --- | --- |
| Build and run the editor, edit your first save | [[Getting Started]] |
| Know what every byte of a save means | [[Save Format]] |
| Script edits or build a tool (VB.NET, C#, F#) | [[Library API]] |
| Help research the unknown parts, or contribute | [[Research Notes]] |

## Where the project stands

- ✅ Offsets were checked against **one real Sourcenext save**. Loading and saving it gives the same bytes, and every edit is covered by tests.
- ⚠️ **Not yet confirmed in the game:** that edited saves load, and whether the save has a checksum.
- ⚠️ Some values are still unknown: save names, room/event ids, the unit of the time counter, and some item attributes (see [[Research Notes]]).

## Credits

Save offsets and item values come from the hex editing guide by "Shockproof" Jamo Koivisto on [GameFAQs](https://gamefaqs.gamespot.com/pc/431704-resident-evil-3-nemesis/faqs/36465). Inventory sprites were ripped by Ultimecia ([The Spriters Resource](https://www.spriters-resource.com/playstation/resi3/asset/26073/)). *Resident Evil* is a trademark of Capcom; this is an unofficial fan tool. Licensed under MIT.
