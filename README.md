# GomokuMozeq

Výkonný herní engine pro piškvorky (Gomoku) s grafickým uživatelským rozhraním implementovaný v C#. Engine využívá pokročilé algoritmy včetně Principal Variation Search, paralelního prohledávání a sofistikované heuristické funkce založené na analýze hrozeb.

## Klíčové vlastnosti

- **Nekonečná dynamická hrací deska** - automaticky se přizpůsobuje rozsahu tahů
- **Principal Variation Search (PVS)** s iterativním prohlubováním
- **Paralelní prohledávání** herního stromu pro maximální výkon
- **Transpoziční tabulka** s Zobrist hashingem
- **Přírůstkové vyhodnocování** pozic založené na analýze hrozeb
- **Multiplatformní GUI** postavené na Avalonia UI
- **Konzolový režim** pro testování a ladění

## Požadavky

- .NET 9.0 SDK nebo novější
- Windows, Linux nebo macOS
- Minimálně 512 MB RAM (doporučeno 1 GB)

## Instalace a spuštění

### Kompilace projektu
```bash
dotnet build -c Release
```

### Grafické rozhraní (GUI)
```bash
cd GomokuMozeq.UI
dotnet run -c Release
```

### Konzolový režim
```bash
cd GomokuMozeq.Cli
dotnet run -c Release
```

## Ovládání

### GUI režim
- **Myš:** Levé tlačítko pro umístění symbolu, kolečko pro posun zobrazení
- **Klávesnice:** Šipky pro posun, Ctrl+N pro novou hru, F1 pro zobrazení souřadnic
- **Obtížnost:** Výběr ze tří úrovní (Easy/Medium/Hard)

### Konzolový režim
Tahy se zadávají ve formátu `x y`:
```
Enter move as "col row" (or q to quit): 0 0
```

## Výkon

Na běžném hardwaru (Intel i7, 16 GB RAM) engine dosahuje:
- 100,000 - 500,000 vyhodnocených pozic za sekundu
- Hloubka 8 za méně než 1 sekundu
- Hloubka 12 za 5-30 sekund podle složitosti pozice

## Architektura

Projekt je rozdělen do tří hlavních modulů:

- **GomokuMozeq.Core** - Jádro enginu (algoritmy, vyhodnocování, datové struktury)
- **GomokuMozeq.UI** - Grafické rozhraní (Avalonia UI)
- **GomokuMozeq.Cli** - Konzolová aplikace

## Testování

```bash
dotnet test
```

## Dokumentace

Kompletní dokumentace je dostupná v LaTeX formátu:
- [Dokumentace (LaTeX)](docs/dokumentace.tex)

Pro vygenerování PDF:
```bash
cd docs
pdflatex -shell-escape dokumentace.tex
```
