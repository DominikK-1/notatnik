# Runda 5 – wynik na dysku (meta-prompt)

## Nazwa pliku

`notes.json` *(podmień na dokładną nazwę pliku `.json` z dysku, jeśli nazywa się inaczej)*

## Zawartość pliku

```json
[
  {
    "Id": "ea25c3e5-4eec-4fc9-a07a-972f7ac407fa",
    "Title": "Notatka - 5.1",
    "Content": "Tre\u015B\u0107 notatki\r\nwielolonijkowej\r\nz polskimi znakami\r\n",
    "UpdatedAt": "2026-12-03T11:01:31.3322902+01:00"
  }
]
```

## Obserwacje (Runda 5)
- Po poproszeniu modelu o ulepszenie prośby z Rundy 1 i uruchomieniu jej w nowym wątku, aplikacja ponownie wybrała zapis w formacie **JSON** zamiast Markdown (`notatki.md`), ponieważ ulepszony prompt nie narzucał sztywno formatu pliku.
- Zachowano podział na wiele linii (`\r\n`), natomiast polskie znaki w pliku tekstowym zapisały się jako sekwencje ucieczki Unicode (`\u015B`, `\u0107`).