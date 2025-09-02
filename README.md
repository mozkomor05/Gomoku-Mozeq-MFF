# GomokuMozeq

Výkonný herní engine pro piškvorky (Gomoku) s grafickým uživatelským rozhraním implementovaný v C#. Engine využívá
pokročilé algoritmy včetně Principal Variation Search, paralelního prohledávání a sofistikované heuristické funkce
založené na analýze hrozeb.

## Požadavky

- .NET 9.0 SDK nebo novější
- Windows, Linux nebo macOS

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

Kompletní dokumentace je dostupná v následujících formátech:

- [Dokumentace (LaTeX)](docs/dokumentace.tex)
- [Dokumentace (PDF)](docs/dokumentace.pdf)

Pro vygenerování PDF:

```bash
cd docs
pdflatex -shell-escape dokumentace.tex
```
