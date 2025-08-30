# Gomoku Mozeq – Dokumentace
*(verze 2025-08-30)*  

---

## 1  UŽIVATELSKÁ ČÁST
### 1.1 Požadavky
* .NET 8 SDK  
* Linux, macOS nebo Windows  
* (Volitelné) GPU akcelerované GUI – knihovna Avalonia

### 1.2 Spuštění
```bash
# příkazová aplikace (terminálová hra X vs AI)
dotnet run --project GomokuMozeq.Cli
# grafické rozhraní
dotnet run --project GomokuMozeq.UI
```

### 1.3 Ovládání
* **CLI** – zadávejte souřadnice „sloupec řádek“, např. `0 1`.  
* **GUI** – klikněte myší na volné pole.  
  * Zeleně se zvýrazní poslední tah AI, oranžová linka označuje výherní pětici.  
  * Po skončení hry stiskněte **Reset Game**.

### 1.4 Konfigurace obtížnosti
V obou variantách lze přepínat obtížnost **Easy / Medium / Hard**.  
V CLI se předává argumentem `--difficulty`, v GUI tlačítky v postranním panelu.

---

## 2  PROGRAMÁTORSKÁ ČÁST
### 2.1 Architektura řešení
```
┌───GomokuMozeq.Core──────── business-logika, AI, datové struktury
│   ├─ Models/       immutable recordy (BoardPoint, Move, …)
│   ├─ Eval/       Threat-based ohodnocování a generátor tahů
│   └─ Search/     PVS + iterative deepening + transpoziční tabulka
├───GomokuMozeq.Cli───────── textové rozhraní
└───GomokuMozeq.UI────────── Avalonia GUI
```

### 2.2 Fixní reprezentace hrací plochy
* **`FixedArrayBoard`** používá **byte[]** velikosti `512 × 512`.  
  * Jeden bajt = stav pole *(‐1 = O, 0 = prázdné, 1 = X)*.  
  * Vkládání kamene je O(1), čtení cache-friendly, žádné přepočty bitových masek.  
* Proč 512×512?  
  * Gomoku je vyřešeno – prvního hráče není možné „zahnat“ mimo tuto oblast,  
    přesto je pole dostatečně velké, aby simulovalo „nekonečno“.  
  * V RAM zabere ~256 KiB, tedy zanedbatelné.

### 2.3 Viditelné tahy
* Místo generování všech prázdných polí se udržuje **„visibility set“**  
  – kamkoliv do vzdálenosti 2 od existujících kamenů.  
* Díky tomu je branching factor ~100 místo statických 250 k.

### 2.4 Ohodnocení pozice
* **Threat model**: klasifikuje úseky (open four, blocked three, …) → vážené skóre.  
* `ThreatSet` je hodnotový typ se statickým polem `fixed int[14]`; přičtení/odčtení
  je pouhý inkrement + akumulace double, tedy extrémně rychlé.

### 2.5 Vyhledávání
* **Iterative deepening PVS** (nega-alpha) s quiescence vyhodnocením.  
* **Transposition table** (256 MiB) indexovaná bitovým maskem;  
  k pozici se ukládá hash, hloubka, hodnota a nejlepší tah (pro move-ordering).  
* **Move ordering**  
  1. hash-move  
  2. třída „killer“ tahů – okamžitá výhra / blok soupeřovy výhry  
  3. heuristické skóre z threat analýzy  
* Paralelní průchod kořeny: `Parallel.ForEach` až `Par.MaxThreads`.

### 2.6 Rozšiřitelnost
* Evaluátor implementuje rozhraní `IIncrementalEvaluator`; lze snadno
  nahradit jiným heuristickým modulem (např. pattern database, RL-policy).  
* GUI i CLI sdílí stejný `GomokuGame` orchestr – nové front-endy přidáte bez zásahu
  do AI.

---

## 3  UKÁZKY POUŽITÍ
### 3.1 Spuštění testů
```bash
dotnet test
```

### 3.2 Typická CLI partie
```
. . . . .
X O X O X      X (0,0) played
. . . . .
...
AI (Player O) is thinking…
depth 6 | nodes 1 234 567 | time 950 ms | nps 1 299 000
```

### 3.3 GUI
Po spuštění `dotnet run --project GomokuMozeq.UI` se otevře okno –  
obrázky a GIF-y vložte sem.

---

© 2025 David Moškoř – volně šiřitelné pod licencí MIT
