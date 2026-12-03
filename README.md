# Notatnik (Avalonia)

Prosta aplikacja desktopowa do tworzenia, edycji i usuwania notatek zapisywanych w pliku `notatki.md` w folderze projektu (format Markdown z Rundy 4, kodowanie UTF-8 bez BOM z pełnym wsparciem polskich znaków, najnowsza notatka na górze pliku oraz obsługa błędów zapisu wyświetlana pod przyciskiem zapisu).

## Powtórka Rundy 1 i niedeterminizm modelu

Porównanie plików `rundy/runda-1.md` oraz `rundy/runda-1-powtorka.md` (ta sama jednozdaniowa prośba bez określonego formatu pliku):

- **Co pozostało takie samo:** w obu podejściach model wybrał format JSON (`notes.json`) i domyślne escapowanie polskich znaków jako sekwencje Unicode (`\u015B`, `\u0107`, `\u0119`, `\u0105`).
- **Co się różni:**
  - nazewnictwo kluczy zmieniło się z PascalCase (`Id`, `Title`, `Content`, `UpdatedAt`) na camelCase (`id`, `title`, `content`, `createdAt`),
  - w pierwszym uruchomieniu model zapisał dodatkowe pole `FormattedDate` i użył nazwy `UpdatedAt`, a w powtórce pominął pole sformatowanej daty i nazwał znacznik czasu `createdAt`,
  - zmieniła się kolejność wpisów: w `runda-1.md` nowsza notatka (`Notatka nr. 2`) trafiła na początek listy, natomiast w `runda-1-powtorka.md` notatki zapisały się w kolejności dodawania (`Notatka nr. 1` przed `Notatka nr. 2`).

**Wniosek o rundach 1–4:** Niedeterminizm modelu mógł odpowiadać za drobne rozbieżności między rundami (takie jak dodatkowa pusta linia między wpisami w rundzie 3 albo detale pól w klasie `Note`), ale przejście z przypadkowego pliku JSON do spójnego `notatki.md` z polskimi znakami i najnowszym wpisem na górze wynikało niemal w całości z jawnego określenia formatu i dołączenia przykładów.

## Rada z oficjalnej dokumentacji producenta modelu

- **Źródło:** Google Gemini API – [Prompt design strategies](https://ai.google.dev/gemini-api/docs/prompting-strategies)
- **Data odczytania:** 2026-12-05
- **Rada:** Oddzielaj poszczególne części promptu (instrukcje, ograniczenia, dane wejściowe i przykłady) za pomocą spójnych separatorów, takich jak tagi XML (np. `<instructions>`, `<format>`, `<examples>`), i trzymaj się jednego stylu struktury w całej prośbie.
- **Wpływ na notatnik:** Wydzielenie specyfikacji pliku i przykładów w osobnych blokach `<format>` oraz `<examples>` sprawiło, że model nie pomieszał treści przykładowych notatek z logiką programu i dokładnie odwzorował nagłówek `## YYYY-MM-DD HH:mm — Tytuł` oraz pojedynczą pustą linię między wpisami w `Services/NoteStorage.cs`.

## Uruchomienie i testy

```bash
dotnet build notatnik.csproj
dotnet test notatnik.Tests/notatnik.Tests.csproj
```
