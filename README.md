# Zápočtový program: GomokuMozeq

Silný engine na piškvorky na nekonečné hrací desce napsaný v jazyce C#, využívající Principal Variation Search, transpoziční tabulku, komplexní
přírůstkové vyhodnocování hry s řazením tahů atd. Hru lze hrát v konzoli nebo s grafickým uživatelským
vytvořením pomocí AvaloniaUI.

## Specifikace

Hra piškvorky je známá hra pro dva hráče, kteří se střídají v kreslení koleček a křížků na hrací plochu. Hrací plocha je
obvykle čtvercová a je rozdělena na políčka. Hráči se střídají v kreslení koleček a křížků na volná políčka. Hráč, který
jako první vytvoří souvislou řadu pěti svých symbolů, vyhrává. Řada může být vodorovná, svislá nebo diagonální.

V C# s použitím frameworku AvaloniaUI implementuji hru piškvorky proti počítači, který bude ke svým tahům používat
optimalizovaný algoritmus minimax s alpha-beta ořezáváním, omezenou hloubkou a statickou ohodnocovací funkcí. Hra bude
hratelná na nekonečné dynamické desce. Projekt budu přepisovat z Pythonu (
viz. https://gitlab.mff.cuni.cz/moskord/piskvorky-zapoctvy-projekt), avšak nebude to tak triviální úkol, neboť se budu
muset seznámit s multithreadingem v C# a naučit se s AvaloniaUI (včetně psaní vlastních prvků, protože implementace
nekoneční desky nejspíše nebude triviální). Dále mám v plánu rozšířit projekt o další optimalizace, jako je Lazy SMP
atd. a celkově se budu snažit vylepšit sílu enginu a optimalizovat prohledávání herního stromu. Mým cílem je, aby
počítač byl pro člověka prakticky neporazitelný a jeho uvažování bylo co nejrychlejší.

## Instalace a spuštění

TODO

[//]: # (*Pokud je váš program v C#, stačí upravit JMENO_PROJEKTU níže a případně doplnit další informace ke spuštění &#40;jestli má nějaké parametry, vstupní soubory, ...&#41;. Pokud je parametrů hodně nebo je potřeba nějaký speciální formát vstupních souborů, nechte tuto sekci jen stručnou a podrobněji to popište v uživatelské dokumentaci &#40;a sem dejte odkaz&#41;. Pokud je program v jiném programovacím jazyce nebo pro spuštění vyžaduje instalaci nějakých knihoven či nástrojů, tuto sekci vhodně upravte, abych byl při kontrole schopen nainstalovat si vše potřebné a program spustit.*)

[//]: # ()

[//]: # (Pro spuštění přejděte do složky `JMENO_PROJEKTU` a spusťte příkaz `dotnet run`.)

## Dokumentace

TODO (PDFs)

*Tady bude rozcestník k dokumentaci k vašemu programu. Pokud je to potřeba, upravte odkazy na soubory s dokumentací.
Pokud dokumentaci nepíšete v Markdownu, uveďte zde, kde ji najdu (např. odkaz na PDF soubor).*

* [Uživatelská dokumentace](docs/user.md)
* [Ukázky použití](docs/examples.md)
* [Programátorská dokumentace](docs/programmer.md)
