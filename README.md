# Vini's Weapon Pack

Adds 15 firearms and launchers to SPT, most of them from the World War era, each with its own parts, presets and trader offers.

**Author:** viniHNS
**Version:** 1.0.0
**SPT version:** 4.1.6
**License:** MIT

---

## Weapons

| Weapon | Caliber |
|---|---|
| Springfield M1 Garand | .30-06 |
| Johnson M1941 | .30-06 |
| Springfield M1892 Krag | .30-06 |
| Remington No. 1 Rolling Block | .45-70 |
| Winchester Model 1897 Trench Gun | 12ga |
| MG 34 | 7.62x51 |
| MP 40 | 9x19 |
| Luger P08 | 9x19 |
| Mauser C96 M1916 "Red 9" | 9x19 |
| Md. 98 "Dracula" | 9x19 |
| FP-45 Liberator | .45 ACP |
| Pfannl Kolibri | 2.7x9 |
| SVU-A | 7.62x54R |
| IMBEL IA2 | 5.56x45 |
| Panzerfaust 60 | - |

Item names and descriptions are available in English, Portuguese and Russian.

---

## Requirements

- SPT **4.1.6**
- WTT-CommonLib **3.0.6** or a newer 3.0.x
- Lots of Ammo **2.0.2** or a newer 2.0.x

The M1873 "Trapdoor" mod is optional. When it is installed, the .45-70 rounds are sold through it; otherwise this mod puts them on sale at Jaeger.

---

## Installation

1. Install the requirements above.
2. Extract `VinisWeaponPack.zip` into your game folder. The files should end up in:
   ```
   <game folder>/SPT_Runtime/user/mods/VinisWeaponPack/
   <game folder>/BepInEx/plugins/VinisWeaponPack.dll
   ```
3. Start the SPT server and the game as usual.

Both parts are needed: the server mod adds the items, and the client plugin handles the M1 Garand, Krag, Johnson and MP 40 mechanics.

Before removing the mod, get rid of its items in your profile.

---

## Configuration

The M1 Garand options are in the BepInEx configuration menu (F12), under **Vini's Weapon Pack**:

| Option | Default | What it does |
|---|---|---|
| Eject Empty Clip | on | The empty en-bloc clip is thrown out after the last round and can be picked up again |
| Clip Eject Speed | 2.6 | How hard the empty clip is thrown, in metres per second |
| Bolt Slams Home On Its Own | 0.3 | Chance that the bolt closes by itself after reloading an empty rifle |

---

## Building

Requires the .NET 10 SDK and an SPT 4.1.6 install for the client references.

```sh
git clone https://github.com/viniHNS/Vini-s-Weapon-pack.git
cd Vini-s-Weapon-pack
dotnet build viniWW2Collection.csproj -c Release -p:SptGameDir="<game folder>" -p:SptModsDir="<game folder>/SPT_Runtime/user/mods"
```

This builds the server mod and the client plugin, copies both to that install and creates `VinisWeaponPack.zip`.
