# Prompt-Protokoll

| Nr. | Uhrzeit | Werkzeug und Modell | Prompt (wörtlich) | Ergebnis genutzt? | Übernommen, geändert, verworfen – und warum |
| --- | --- | --- | --- | --- | --- |
| 1 | 09.12.2026, 10:12 | ChatGPT, GPT-6.2 | Lege für das Projekt eine Git Repo an | Repo-Vorlage erstellt; Übernahme noch zu bestätigen | Git-Initialisierung, Dokumentationsvorlagen und .gitignore vorgeschlagen bzw. erstellt; noch kein Datenmodell implementiert. |
| 2 | 09.12.2026, Uhrzeit nicht erfasst | ChatGPT, GPT-6.2 | mach das das Datenmodell so ausschaut | Vorlage für Entwurf verwendet | Das hochgeladene ER-Diagramm mit acht Entitäten wurde in DESIGN.md übernommen; keine zusätzlichen Entitäten eingeführt. |
| 3 | 09.12.2026, Uhrzeit nicht erfasst | ChatGPT, GPT-6.2 | mach annahmen zum Programm und dokumentiere die, damit man das Ordentlich programmieren kann | Entwurf erstellt; fachliche Übernahme noch zu bestätigen | Geschäftsregeln, Sonderfälle, Löschverhalten, Zeitmodell, DB-Constraints und Testplan ergänzt, um die spätere Implementierung eindeutig zu machen. Freigabe noch ausständig. |
| 4 | 09.12.2026, Uhrzeit nicht erfasst | ChatGPT, GPT-6.2 | implementiere die Datenbank mit EF Core sie soll können (in den fotos). Das sollst du mit Views Trigger und abfragen machen | Implementierungsentwurf erstellt | Acht Entitäten, Fluent API, Seed, Views, Trigger, LINQ-Abfragen, Pflicht-API und Testdateien ergänzt. Migration wird auf Zielrechner erzeugt; Tests noch ausständig. |
| 5 | 09.12.2026, Uhrzeit nicht erfasst | ChatGPT, GPT-6.2 | arbeite nach ponytail prinzip und sollst DataAcess Layer machen und BussnissLogic Layer und API Layer mit jeweils ihrem eigenen Projekt und folder aufbau umsetzten. Lass soviel wie möglich mit codegeneratoren erstellen damit du keine Coding errors unnötig machst. Das Backend kriegt sein eigenes .slnx file und das Frontend auch. | Refactoring erstellt | Drei Backend-Projekte, zwei Solutions, konkrete DAL-Abfragen, fachliche Fehler und DTOs in BLL; EF-CLI lokal gepinnt. SDK fehlt, daher Generatoren und Build noch nicht ausgeführt. |
| 6 | 09.12.2026, Uhrzeit nicht erfasst | ChatGPT, GPT-6.2 | implementiere Interfaces mit dem das Alles austauschbarer wird. | Refactoring erstellt | Zwei Interfaces aus bestehenden Methodensignaturen abgeleitet, DI umgestellt, SQL-Konflikte im DAL gekapselt und TimeProvider injiziert. Kein zusätzliches generisches Repository; Build und Live-Tests ausständig. |
| 7 | 09.12.2026, 12:03 | ChatGPT, GPT-6.2 | Jetzt implantiere alle endpoints so da sie dem Aufgaben in der PDF so zurecht komme | Implementierungsentwurf erstellt | Pflichtrouten geprüft, A9/A10 mit Reservierungstrigger und Statistikabfragen ergänzt, Swagger UI und Scalar angeschlossen, Testrequests und HTTP-Prüfskript ergänzt. Build und SQL-Server-Tests ausständig. |
| 8 | 09.12.2026, Uhrzeit nicht erfasst | ChatGPT, GPT-6.2 | Statistiken und so sollen mit cubes in der Datenbank gemacht werden. Und geh nochmal über das ganze repo und räum alles sauber auf. Du kannst alles umbauen so daß es optimal ist | Refactoring erstellt | SQL CUBE statt doppelter LINQ-Aggregation, versionierte SQL-Objekte, separate EF-Konfigurationen und DTOs, gemeinsame Projektparameter, Tests und Dokumentation angepasst. Build und SQL-Server-Tests ausständig. |
| 9 | 09.12.2026, Uhrzeit nicht erfasst | ChatGPT, GPT-6.2 | Siehe wörtlichen Prompt unten | Refactoring erstellt | Cube-View statt TVF, EF-Keyless-Mapping und SQL-seitige Zeitfilterung/Summierung; API unverändert. |
| 10 | 09.12.2026, Uhrzeit nicht erfasst | ChatGPT, GPT-6.2 | Noch mehr wie sowas fixxen | Refactoring erstellt | Drei wiederverwendbare SQL-Sichten, erweiterte Geräte-View, weniger Datenbankabfragen bei Mehrgeräteausleihe, EF-Navigation und Tests. Keine Änderung der REST-Verträge. Live-Tests ausständig. |
| 11 | 09.12.2026, Uhrzeit nicht erfasst | ChatGPT, GPT-6.2 | Aber die views greifen auf die cubes zu und du hast du cubes nciht abgeschafft oder | Erläuterung | Dynamischen Cube von materialisierten Aggregaten unterschieden. |
| 12 | 09.12.2026, Uhrzeit nicht erfasst | ChatGPT, GPT-6.2 | Und die cubes entstehen mit triggern | Architekturentscheidung | Triggerbasierte Materialisierung statt dynamischer Berechnung besprochen. |
| 13 | 09.12.2026, 13:32 | ChatGPT, GPT-6.2 | Gib mir den Link zum gut repo | ZIP bereitgestellt | Lokales Git-Repository verlinkt; kein Remote vorhanden. |
| 14 | 09.12.2026, Uhrzeit nicht erfasst | ChatGPT, GPT-6.2 | implementiere es und lade es auf git hoch alles | Implementierung erstellt | Materialisierte Cube-Tabelle, gezielter Refresh in Triggern, Tests und Dokumentation; GitHub-Remote konnte nicht angelegt werden. Build und SQL-Tests ausständig. |

Prompt 9 (wörtlich):

```text
SELECT
    d.CategoryId,
    li.DeviceId,
    GROUPING_ID(
        d.CategoryId,
        li.DeviceId
    ) AS GroupingId,
    COUNT_BIG(*) AS LoanCount
FROM dbo.LoanItems li
JOIN dbo.Loans l ON l.Id = li.LoanId
JOIN dbo.Devices d ON d.Id = li.DeviceId
WHERE l.LoanedAt >= @FromUtc
  AND l.LoanedAt < @ToUtc
GROUP BY CUBE (d.CategoryId, li.DeviceId);

Kannst du die abfragen nicht als View in die Datenbank verlagern
```

## Quellen

- Arbeitsauftrag: LabLend 2.0 – Datenmodell selbst entwerfen, REST-API mit C#, EF Core, Swagger & Scalar (Unterrichtsunterlage).
- Vom Schüler bereitgestelltes ER-Diagramm (Bild, 09.12.2026).
- https://learn.microsoft.com/en-us/ef/core/providers/sql-server/misc (SQL OUTPUT bei Triggern)
- https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/managing (SQL-Objekte in Migrationen)
- https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.SqlServer/11.0.0 (Paketversion)

- https://ponytail.dev/docs (Ponytail/YAGNI)
- https://learn.microsoft.com/en-us/dotnet/articles/core/tools/dotnet-sln (SLNX und CLI)
- https://learn.microsoft.com/en-us/ef/core/cli/dotnet (EF-CLI, Projekt und Startup-Projekt)

- https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/using-openapi-documents?view=aspnetcore-11.0
- https://www.nuget.org/packages/Swashbuckle.AspNetCore.SwaggerUI/10.0.0
- https://www.nuget.org/packages/Scalar.AspNetCore/2.16.8

- https://learn.microsoft.com/en-us/sql/t-sql/queries/select-group-by-transact-sql (GROUP BY CUBE)
- https://learn.microsoft.com/en-us/sql/t-sql/functions/grouping-id-transact-sql (Grouping IDs)
- https://learn.microsoft.com/en-us/ef/core/querying/raw-sql (parametrisierte SqlQuery-Abfragen)

- https://learn.microsoft.com/en-us/ef/core/modeling/query-types (Keyless Views)
- https://learn.microsoft.com/en-us/ef/core/querying/complex-query-operators (SQL-seitige GroupBy-/Sum-Übersetzung)

- https://learn.microsoft.com/en-us/ef/core/saving/related-data (EF-Graph speichern)
- https://learn.microsoft.com/en-us/ef/core/querying/related-data/eager (Include)
- https://learn.microsoft.com/en-us/sql/t-sql/statements/create-view-transact-sql (Views)

- https://learn.microsoft.com/en-us/sql/relational-databases/system-stored-procedures/sp-getapplock-transact-sql (transaktionsgebundene Sperren)
- https://learn.microsoft.com/en-us/sql/relational-databases/tables/use-table-valued-parameters-database-engine (Zeitpunkte als Tabellenparameter)

## Reflexion

Am Projektende selbst in 8–12 Sätzen beantworten:

- Welcher Prompt war am hilfreichsten, und warum?
- Wo passte der KI-Vorschlag zum Datenmodell nicht zu den Anforderungen?
- Wo lag die KI technisch falsch oder war veraltet?
- Welche Entscheidung wurde bewusst ohne KI getroffen?
- Was würde beim nächsten Mal anders gefragt?


## Weitere Prompts nach der Cube-Implementierung (09.12.2026)

| Nr. | Uhrzeit | Werkzeug und Modell | Prompt (wörtlich) | Ergebnis |
| --- | --- | --- | --- | --- |
| 15 | nicht erfasst | ChatGPT, GPT-6.2 | kann ich dir die rechte dazu geben | GitHub-Berechtigungen erläutert. |
| 16 | nicht erfasst | ChatGPT, GPT-6.2 | ist erstellt | Repository ermittelt. |
| 17 | nicht erfasst | ChatGPT, GPT-6.2 | push es rauf | Upload über GitHub-Anbindung versucht. |
| 18 | nicht erfasst | ChatGPT, GPT-6.2 | nutze das github plugin | Quellcode über Git-Objekte übertragen. |
| 19 | nicht erfasst | ChatGPT, GPT-6.2 | nix da | Upload vervollständigt und main aktualisiert. |
| 20 | nicht erfasst | ChatGPT, GPT-6.2 | jetzt mach das Frontend dazu | Responsive Werkstättenverwaltung, Same-Origin-API-Proxy, Anbindung an alle 17 API-Operationen. Keine neue Framework-Abhängigkeit, keine Backend-Vertragsänderung. Live-Tests ausständig. |
