# LabLend 2.0

Geräteausleihe einer HTL-Werkstätte – C# / .NET 11, EF Core Code-First, SQL Server Enterprise, ASP.NET Core REST-API.

## Projektstand

Phase 1: neun Entitäten nach ER-Diagramm und fachliche Annahmen in [DESIGN.md](DESIGN.md). Freigabe durch die Lehrkraft ist noch zu bestätigen. Phase 2 und die Pflicht-API aus Phase 3 liegen als Implementierungsentwurf vor. Kein .NET SDK und kein SQL Server in der Erstellungsumgebung: Build, Migration und Live-Tests stehen aus. Die 13 Pflichtrouten wurden geprüft und um vier Routen für A9 und A10 ergänzt (17 insgesamt). Swagger UI und Scalar verwenden dasselbe generierte OpenAPI-Dokument. Die Screenshots sowie die Ausführung der Tests stehen noch aus.

## Projektstruktur (Ponytail / YAGNI)

```text
Backend/
  Backend.slnx
  LabLend2.DAL/          EF Core, SQL und Datenzugriff
    Data/               DbContext, SQL-Migration-Helfer
      Configurations/   Eine Fluent-API-Konfiguration pro Entität
    Entities/           Relationale Entitäten und Condition-Enum
    Views/              Keyless Read Models und Cube-Ergebnis
    Interfaces/         ILabLendData, DataConflictException
    Queries/            EF-Implementierung, Transaktionen
    Migrations/         EF-generierte Migrationen und Snapshot
      Sql/Initial/      Versionierte Cube-Tabelle, Views, Trigger
    Sql/                Beispielabfragen und direkte SQL-Tests
  LabLend2.BLL/          Geschäftsregeln
    Interfaces/         ILabLendService
    Contracts/          Request-/Response-Records
    Services/           Validierung, Ausleihe und Rückgabe
  LabLend2.Api/          ASP.NET Core HTTP-Schicht
    Controllers/        REST-Endpunkte
    Program.cs          DI, Fehlerbehandlung, OpenAPI
    DesignTimeFactory.cs EF-Design-Time-Konfiguration
Frontend/
  Frontend.slnx
  LabLend2.Web/          Separates ASP.NET-Core-Frontend
    wwwroot/            HTML/CSS/JS, REST-Client
```

Abhängigkeiten: API → BLL → DAL → SQL Server. Controller erhalten `ILabLendService`, die BLL erhält `ILabLendData`. Nur der Composition Root (`Program.cs`) kennt beide konkreten Implementierungen und registriert sie. Die API referenziert den DAL zusätzlich für DI, Design-Time-Konfiguration und den providerunabhängigen `DataConflictException`. Keine generischen Repository-Interfaces, kein zusätzlicher Unit of Work, kein AutoMapper, kein CQRS. EF Core bleibt die einzige Unit of Work; ein DbContext pro HTTP-Request.

### Implementierungen austauschen

```csharp
builder.Services.AddScoped<ILabLendData, LabLendData>();
builder.Services.AddScoped<ILabLendService, LabLendService>();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
```

Für einen anderen Datenzugriff wird eine Implementierung von `ILabLendData` registriert. Sie muss die dokumentierte Änderungsverfolgung, generierten IDs, atomaren Transaktionen, Verfügbarkeit, Integritätsregeln und Fehlersemantik bereitstellen. Für einen anderen Geschäftslogik-Service genügt eine Implementierung von `ILabLendService`. Die Controller bleiben unverändert. Der .NET-eigene `TimeProvider` kann für BLL-Tests ersetzt werden. Die SQL-Views und Trigger verwenden weiterhin die SQL-Server-Uhr.

Die Interfaces enthalten keine EF-Core-Typen. Entities und Read Models bleiben bewusst im DAL-Projekt. Ein echter Wechsel des Datenbankprodukts erfordert zusätzlich providerangepasste Migrationen, Views, Trigger und Konfiguration. Eine alternative Implementierung oder automatisierte Mock-Tests sind noch nicht enthalten. Das ER-Modell bleibt unverändert; die API wurde um die Kür-Routen erweitert.

Gemeinsame .NET-Einstellungen sind in `Directory.Build.props`, Formatvorgaben in `.editorconfig`. Frontend und Backend werden separat gebaut. Das responsive Frontend verwendet HTML, CSS und JavaScript ohne zusätzliche Frameworks. Der ASP.NET-Core-Host leitet /api-Anfragen serverseitig an das konfigurierte Backend weiter.

## Startanleitung

Voraussetzungen: .NET 11 SDK, SQL Server Enterprise (Schulinstanz), Datenbankberechtigung, Internetzugriff für NuGet. Bei Linux zusätzlich Python 3 für das Setup-Skript. Die SQL-Server-Zeitzone `W. Europe Standard Time` entspricht der fachlichen Zeitzone Europe/Vienna. Datenbankname: `LabLend2_Seiler` (Einzelabgabe angenommen).

1. Connection String lokal konfigurieren. Beispiel für Windows-Authentifizierung (Servernamen ersetzen):

   ```powershell
   cd Backend/LabLend2.Api
   dotnet user-secrets set "ConnectionStrings:LabLend" "Server=SCHULSERVER;Database=LabLend2_Seiler;Integrated Security=True;TrustServerCertificate=True"
   cd ../..
   ```

   Bei SQL-Authentifizierung stattdessen den tatsächlichen Connection String als User Secret oder Umgebungsvariable `ConnectionStrings__LabLend` setzen. Kein Passwort committen. `TrustServerCertificate=True` nur für die lokale Schulübung, wenn das Zertifikat nicht vertrauenswürdig installiert ist.

2. Aus dem Repo-Wurzelverzeichnis Initial-Migration, ModelSnapshot und SQL-Skript erzeugen sowie die DB aktualisieren:

   Windows PowerShell:

   ```powershell
   .\scripts\setup-db.ps1
   ```

   Linux:

   ```bash
   ./scripts/setup-db.sh
   ```

   `dotnet tool restore` stellt die lokale, auf 11.0.0 festgelegte EF-CLI wieder her; eine globale Installation ist nicht nötig. Die Skripte generieren die Migration aus der Fluent API, ergänzen Cube-Tabelle, Refresh-Prozedur, Views und Trigger nach dem Seed und erzeugen `initial.sql` mittels EF. Die generierten Dateien danach in Git committen. Einmal angewendete Initial-Migration und deren SQL-Ressourcen anschließend nicht mehr bearbeiten; Änderungen als neue Migration erstellen. Die frühere handgeschriebene Schemavorschau wurde entfernt; `initial.sql` ist das einzige exportierte Gesamtschema.

3. API starten (PowerShell):

   ```powershell
   cd Backend/LabLend2.Api
   $env:ASPNETCORE_ENVIRONMENT = 'Development'
   dotnet run --urls http://localhost:5080
   ```

   Linux: `ASPNETCORE_ENVIRONMENT=Development dotnet run --urls http://localhost:5080` im Projektordner. OpenAPI: `http://localhost:5080/openapi/v1.json`. Swagger UI: `http://localhost:5080/swagger`. Scalar: `http://localhost:5080/scalar/v1` (Einstieg `/scalar`). Testdatei `Backend/LabLend2.Api/LabLend2.http`.

Falls bereits eine ältere Initial-Migration aus einem früheren ZIP erzeugt wurde, werden deren SQL-Objekte nicht automatisch erneut angewendet. Für dieses Repo ohne generierte Migration eine neue, leere Testdatenbank verwenden. Eine bestehende produktive Datenbank nicht löschen; für diese wäre eine separate Upgrade-Migration nötig.

## Beide Solutions bauen und Frontend starten

Vom Repo-Wurzelverzeichnis:

```bash
dotnet build Backend/Backend.slnx
dotnet build Frontend/Frontend.slnx
dotnet run --project Frontend/LabLend2.Web --urls http://localhost:5081
```

`http://localhost:5081` öffnet die Werkstättenverwaltung. Backend und Frontend müssen gleichzeitig laufen.

## Codegeneratoren

Die Projektdateien und SLNX-Dateien entsprechen den CLI-Templates, wurden mangels SDK in der Erstellungsumgebung aber manuell angelegt. Die bestehenden Quelldateien bleiben erhalten. Die folgenden Befehle zeigen, wie man die Grundstruktur bei einem **neuen, leeren Repository** mit dem .NET-SDK erzeugt (nicht im vorliegenden Repo überschreiben):

```bash
mkdir Backend Frontend
dotnet new sln -n Backend -o Backend --format slnx
dotnet new classlib -n LabLend2.DAL -o Backend/LabLend2.DAL -f net11.0
dotnet new classlib -n LabLend2.BLL -o Backend/LabLend2.BLL -f net11.0
dotnet new webapi -n LabLend2.Api -o Backend/LabLend2.Api -f net11.0 --use-controllers
dotnet sln Backend/Backend.slnx add Backend/LabLend2.DAL Backend/LabLend2.BLL Backend/LabLend2.Api
dotnet add Backend/LabLend2.BLL reference Backend/LabLend2.DAL
dotnet add Backend/LabLend2.Api reference Backend/LabLend2.BLL Backend/LabLend2.DAL
dotnet new sln -n Frontend -o Frontend --format slnx
dotnet new web -n LabLend2.Web -o Frontend/LabLend2.Web -f net11.0
dotnet sln Frontend/Frontend.slnx add Frontend/LabLend2.Web
```

Im vorhandenen Repo generieren `scripts/setup-db.sh` und `scripts/setup-db.ps1` mit `dotnet ef migrations add Initial` das Datenbankschema, die Seed-Operationen und den ModelSnapshot sowie mit `dotnet ef migrations script` das SQL-Skript. Die SQL-Views, Cube-Tabelle, Refresh-Prozedur und Trigger werden über eigene Migration-Aufrufe ergänzt. Kein Database-First-Scaffolding: Code-First ist vorgeschrieben. Standard-CRUD-Controller-Scaffolding würde hier direkt auf den DbContext zugreifen und die BLL umgehen; die vorhandenen schlanken Controller bleiben daher bestehen.

## Datenbanklogik

| Objekt | Aufgabe |
| --- | --- |
| `vw_OpenLoan` | Offene Ausleihpositionen mit Schüler und Fälligkeit (SQL-interne Basis) |
| `vw_NextDeviceReservation` | Frühester Beginn einer noch nicht abgelaufenen Reservierung je Gerät (SQL-interne Basis) |
| `vw_DeviceAvailability` | Gerätestammdaten, Kategorie, maximale Ausleihdauer, offene Fälligkeit, nächste Reservierung und aktuelle Verfügbarkeit |
| `vw_OverdueDevice` | Überfällige offene Positionen inklusive Schüler, Klasse, E-Mail und Fälligkeit |
| `vw_BlockedStudent` | Schüler mit offenen überfälligen Geräten (SQL-interne Basis) |
| `vw_StudentLoanStatus` | Alle Schüler mit Sperrkennzeichen; Existenz und Sperre in einer Abfrage |
| `vw_LoanCube` | SQL-Cube pro UTC-Ausleihzeitpunkt für A10, alle Gruppierungsebenen |
| `IX_Loans_LoanedAt` | Index für die Zeitfilterung der Ausleihen |
| `TR_LoanItems_Rules` | Ausleihdauer und Defektstatus prüfen, Schüler blockieren, Rückgabe absichern, Defekt automatisch melden |
| `TR_Devices_Rules` | Anschaffungsdatum, Inventarnummer mit Historie, Kategorie-/Defektänderung bei offener Ausleihe |
| `TR_Reservations_Rules` | Künftige Reservierungen, keine Überschneidungen, kein Defekt und keine kollidierende offene Ausleihe |
| `TR_Loans_Immutable` | Ausleihkopf vor nachträglicher Änderung/Löschung schützen |
| `IX_LoanItems_OpenDevice` | Gefilterter Unique-Index verhindert gleichzeitige offene Ausleihen desselben Geräts |

Die SQL-Objekte liegen in `Backend/LabLend2.DAL/Migrations/Sql/Initial/`. Abfragen in `Queries.sql`, direkte SQL-Testfälle in `SmokeTests.sql`. Die vier von EF direkt benötigten Views werden als keyless entities per `ToView()` eingebunden; die drei Hilfs-Views werden innerhalb der SQL-Views verwendet. Für Tabellen mit Triggern ist `UseSqlOutputClause(false)` konfiguriert. Schreiboperationen nutzen EF Core; Ausgabe, Rückgabe und Reparatur erfolgen in Serializable-Transaktionen. Ein Deadlock wird als Konflikt zurückgegeben; der Client kann erneut versuchen. Kein automatischer Retry implementiert. Die Mindestanzahl der LoanItems wird durch den Service in einer Transaktion garantiert, nicht durch einen SQL-FK. Direkte SQL-Schreibzugriffe sind Administratoren vorbehalten; kein allgemeiner SQL-Schreibzugriff für Clients.

## Datenzugriff ohne Abfragen pro Gerät

Bei einer Mehrgeräteausleihe liefert `vw_DeviceAvailability` alle benötigten Gerätedaten gesammelt. Die BLL prüft die gewünschte Fälligkeit gegen `MaxLoanDays` und `NextReservationStartDate`, ohne pro Gerät eine weitere SQL-Abfrage auszuführen. Die nächste Reservierung ist die früheste noch nicht abgelaufene; eine zukünftige Reservierung blockiert heute noch nicht die Verfügbarkeit, wohl aber einen Ausleihzeitraum, der ihren Beginn erreicht. Beide Zeitgrenzen sind inklusiv. `vw_StudentLoanStatus` ersetzt die getrennten Existenz- und Sperrabfragen. Damit werden vor dem Speichern nur drei fachliche Leseabfragen benötigt (Schülerstatus, Personalexistenz, alle Geräte), unabhängig von der Anzahl der Geräte.

Ein `Loan` enthält seine `Items` als EF-Navigation. Ein `SaveChangesAsync` speichert den gesamten Graph in der bestehenden Serializable-Transaktion; EF setzt generierte IDs/Fremdschlüssel. Ein einzelner SaveChanges-Aufruf ist nicht gleichbedeutend mit nur einem SQL-Befehl. Das Lesen einer Ausleihe nutzt `Include` und `AsSingleQuery` statt zwei separater Abfragen. Die API-Verträge bleiben unverändert. Zeitabhängige SQL-Views verwenden die SQL-Server-Uhr, der BLL-TimeProvider muss im Betrieb mit ihr übereinstimmen. Die Trigger und Constraints bleiben die maßgebliche zweite Verteidigungslinie; Schreiboperationen werden nicht über Views ausgeführt.

## Statistik mit SQL CUBE (A10)

`dbo.LoanCube` speichert die mit `GROUP BY LoanedAt, CUBE (CategoryId, DeviceId)` berechneten Aggregate pro UTC-Ausleihzeitpunkt. `vw_LoanCube` liest ausschließlich die gespeicherten Werte und ergänzt aktuelle Geräte- und Kategorienamen. Der DAL filtert die Zeitpunkte und summiert nur innerhalb gleicher Gruppierungsebenen; beide Operationen werden per LINQ in SQL übersetzt. So bleiben beliebige Teilzeiträume korrekt:

| GROUPING_ID | Ebene |
| --- | --- |
| 0 | Kategorie und Gerät |
| 1 | Kategorie gesamt |
| 2 | Gerät gesamt |
| 3 | Gesamtsumme |

Die Ebenen sind alternative Ansichten derselben Fakten, nicht addierbare Summanden. Die API verwendet 1–3 und behält ihre bisherigen Ranglisten; Ebene 0 ist per SQL abfragbar. `COUNT_BIG(*)` zählt pro LoanItem, auch nach Rückgabe. EF Core bindet die View über `HasNoKey()` und `ToView()` ein. Der DAL filtert die UTC-Grenzen, gruppiert die View-Zeilen nach den unveränderten Cube-Ebenen, summiert `LoanCount` und sortiert serverseitig. Bei einem leeren Intervall liefert die View keine Zeilen; der Service gibt dann eine Gesamtsumme von 0 zurück. Die BLL validiert die Datumsgrenzen und mappt die Ergebnisse, ohne selbst zu aggregieren. Die redundanten Aggregatdaten sind bewusst materialisiert; keine SSAS-Abhängigkeit.

```sql
SELECT GroupingId, CategoryId, DeviceId, SUM(LoanCount) AS LoanCount
FROM dbo.vw_LoanCube
WHERE LoanedAtUtc >= '2026-11-01' AND LoanedAtUtc < '2026-11-02'
GROUP BY GroupingId, CategoryId, DeviceId
ORDER BY GroupingId, LoanCount DESC;
```

Für beliebige lokale Kalendertage die UTC-Konvertierung in `Sql/Queries.sql` verwenden. Beide HTTP-Datumsgrenzen sind inklusiv; SQL verwendet eine exklusive obere UTC-Grenze. SQL-Tests prüfen die vier Ebenen, Null-/Gesamtsummen sowie exakte Zeitgrenzen; die HTTP-Tests prüfen beide Ranglisten und die Gesamtsumme.

Die Initial-Migration legt die Cube-Tabelle, den Tabellentyp und `dbo.RefreshLoanCube` nach den Seed-Daten an und füllt den Cube einmalig. `TR_LoanItems_Rules` aktualisiert bei neuen Positionen die betroffenen UTC-Zeitpunkte; `TR_Devices_Rules` aktualisiert bei Kategorieänderungen die historischen Zeitpunkte des Geräts. Eine Rückgabe, Reparatur oder Umbenennung verändert die Zählwerte nicht. Historische Kategorien entsprechen der **aktuellen** Kategorie des Geräts, wie im bisherigen dynamischen Cube. Löschungen und Änderungen der Ausleihhistorie bleiben verboten. Der Unique-Index verhindert doppelte Cube-Schlüssel. Die Aktualisierung erfolgt in derselben Transaktion; ein Rollback nimmt auch die Cube-Änderung zurück. Eine transaktionsgebundene Anwendungssperre serialisiert die Aktualisierungen; bei konkurrierenden Deadlocks oder Sperrtimeout kann die API 409 zurückgeben. Nur betroffene Zeitpunkte werden neu berechnet (kein globaler Neuaufbau bei jedem Schreibvorgang). Die Cube-Tabelle ist ein internes SQL-Objekt, kein zusätzliches EF-CRUD-Modell.

## API-Routen

| Methode | Route | Zweck | Statuscodes |
| --- | --- | --- | --- |
| GET | `/api/devices?categoryId=1&available=true` | Geräteliste, optionale Filter | 200, 400 |
| GET | `/api/devices/{id}` | Einzelgerät | 200, 404 |
| POST | `/api/devices` | Gerät anlegen | 201, 400, 404, 409 |
| PUT | `/api/devices/{id}` | Gerät bearbeiten | 204, 400, 404, 409 |
| DELETE | `/api/devices/{id}` | Gerät ohne Historie löschen | 204, 404, 409 |
| GET | `/api/categories` | Kategorien | 200 |
| GET | `/api/categories/{id}` | Einzelkategorie | 200, 404 |
| POST | `/api/categories` | Kategorie anlegen | 201, 400, 409 |
| POST | `/api/loans` | Atomare Ausgabe mehrerer Geräte | 201, 400, 404, 409 |
| GET | `/api/loans/{id}` | Ausleihe inkl. Einzelpositionen | 200, 404 |
| POST | `/api/loans/{loanId}/items/{deviceId}/return` | Einzelrückgabe | 204, 400, 404, 409 |
| POST | `/api/devices/{id}/repair` | Gerät als repariert melden | 204, 404, 409 |
| GET | `/api/loans/overdue` | Überfällige Geräte | 200 |
| GET | `/api/reservations?deviceId=2` | Reservierungen, optional Gerätefilter (A9) | 200, 400 |
| GET | `/api/reservations/{id}` | Einzelreservierung (A9) | 200, 404 |
| POST | `/api/reservations` | Reservierung erstellen (A9) | 201, 400, 404, 409 |
| GET | `/api/statistics/loans?from=2026-09-01&to=2027-06-30` | Geräte- und Kategorienrangliste (A10) | 200, 400 |

Alle Actions besitzen XML-Kommentare und ProducesResponseType-Attribute. Validierungsfehler liefert ASP.NET Core als ValidationProblemDetails, fachliche Fehler werden zentral in ProblemDetails übersetzt. Die Statistik zählt Positionen mit Ausleihbeginn im angegebenen Zeitraum (beide Datumsgrenzen inklusive, Europe/Vienna). Kategorien beziehen sich auf die aktuelle Gerätezuordnung; nur Einträge mit mindestens einer Ausleihe erscheinen. `totalLoanCount` enthält die Gesamtsumme, auch bei leeren Zeiträumen (0). Reservierungen können erstellt und gelesen werden; der im Entwurf optionale Storno-Endpunkt ist nicht erforderlich und wurde nicht implementiert.

## Swagger UI und Scalar

Beide UIs laden ausschließlich `/openapi/v1.json`, generiert mit `AddOpenApi()`. Kein `AddSwaggerGen()`. Nur in Development verfügbar.

| Aspekt | Swagger UI | Scalar |
| --- | --- | --- |
| Navigation | Aufklappbare Gruppen nach Tags und Operationen | Seitenleiste zur Navigation, Dokumentation und Request-Panel |
| Requests | Try it out, Parameter/Body bearbeiten, Execute | Interaktiver HTTP-Client mit Parameter- und Body-Editor |
| Codebeispiele | Zeigt beim Ausführen den curl-Befehl | Bietet auswählbare Client-Codebeispiele für mehrere Sprachen |

Diese Unterschiede sind anhand der Dokumentation beschrieben, nicht anhand ausgeführter Tests. Für die Abgabe alle Requests in beiden UIs ausführen und `swagger.png` sowie `scalar.png` selbst aus der laufenden Anwendung sichern.

## Automatisierte HTTP-Prüfung

Nur gegen eine **frisch migrierte, entbehrliche Testdatenbank** starten: Die Tests ändern Seed-Daten und erzeugen Ausleihen und Reservierungen. Nicht gegen die produktive oder gemeinsam verwendete Schuldatenbank laufen lassen.

```bash
python3 scripts/test-api.py --demo-db --host http://localhost:5080
```

Das Skript benutzt ausschließlich die Python-Standardbibliothek und dynamische Datumswerte/IDs, prüft alle 17 API-Operationen sowie die OpenAPI-Dokumentation und beide UIs. Es prüft insbesondere die atomare Ablehnung einer Ausgabe, unterschiedliche Fälligkeiten, Einzelrückgaben, automatische Defektmeldung, Reparatur, Ausleihsperre, Reservierungskonflikte und Statistikwerte. Es ersetzt nicht die in der PDF geforderten manuellen Tests in Swagger und Scalar.

## Testdaten

- Student 1 (Anna Muster) hat Gerät 1 überfällig seit 9.11.2026 (Fälligkeit 8.11.); Student 2 (Lukas Beispiel) ist nicht gesperrt.
- Staff 1 ist ausgabeberechtigt; Kategorie 1: 7 Tage, Kategorie 2: 14 Tage.
- Gerät 3 ist defekt (historische Rückgabe), Geräte 2, 4 und 5 sind frei.
- `SmokeTests.sql` in SSMS ausführen, anschließend HTTP-Tests mit den tatsächlich zurückgegebenen IDs durchführen. SQL-Tests rollen Datenänderungen zurück, aber Identity-Zähler können steigen. Testfälle sind vorbereitet, nicht ausgeführt.

## Abgabe-Checkliste

- [x] EF-Modell, DbContext, Seed, SQL-Views/Trigger, Pflicht-API und HTTP-Testdatei als Quellcode
- [ ] Build, generierte Migration inkl. Snapshot und `initial.sql` auf Zielsystem prüfen und committen
- [ ] DESIGN.md freigeben lassen und Änderungen bestätigen
- [ ] SQL- und HTTP-Tests ausführen, Ergebnisse festhalten
- [x] Swagger UI und Scalar eingebunden, Vergleich dokumentiert
- [ ] Requests in beiden UIs ausführen und Screenshots sichern
- [ ] PROMPTS.md vervollständigen und Reflexion schreiben
- [ ] Mindestens ein aussagekräftiger Commit je abgeschlossener Phase


## Frontend: Werkstättenverwaltung

Das Frontend ist unter `Frontend/Frontend.slnx` weiterhin ein unabhängiges Projekt. Es besitzt keine Projektreferenz auf das Backend und spricht ausschließlich die REST-API an.

| Ansicht | Funktionen |
| --- | --- |
| Übersicht | Bestandszahlen und überfällige Geräte, direkter Sprung zur Ausleihe |
| Geräte | Suche, Kategorie-/Verfügbarkeitsfilter, Details, CRUD und Reparatur |
| Kategorien | Liste, Details, Anlage mit maximaler Ausleihdauer |
| Ausleihe & Rückgabe | Mehrgeräteauswahl, individuelle Fälligkeiten, Ausleihe per ID öffnen, einzelne Rückgabe mit Zustand |
| Reservierungen | Anlegen, Liste, Gerätefilter und Details |
| Statistiken | Datumsauswahl, Gesamtanzahl, Geräterangliste und Kategorienrangliste aus dem SQL-Cube |

Alle 17 bestehenden fachlichen API-Operationen werden angesprochen. Die Diagramme visualisieren die gelieferten LoanCount-Werte, ohne Ausleihstatistiken selbst zu berechnen. Die Bestandszahlen im Dashboard zählen dagegen lediglich die geladenen aktuellen Listen.

Das Frontend zeigt HTTP-Fehler und die ProblemDetails des Backends an. Schreibvorgänge verwenden Bestätigungsdialoge bzw. Formularvalidierung; parallele Formular-Submits werden blockiert. Die endgültigen Regeln liegen weiterhin in BLL und SQL. Schüler-, Personal- und Lehrkräfte-IDs müssen eingegeben werden, weil die bestehende API keine entsprechenden Listen-Endpunkte enthält. Demo: Schüler 1 oder 2, Personal 1, Lehrkraft 1. Es gibt auch keine allgemeine Ausleihliste; Ausleihen werden über ihre ID oder die Überfälligkeitsliste geöffnet.

Standardmäßig leitet der Frontend-Host relative `/api/...`-Anfragen an `http://localhost:5080` weiter. So ist kein CORS erforderlich. Die Zieladresse wird ausschließlich serverseitig konfiguriert. Für eine andere Backend-Adresse:

```bash
Backend__BaseUrl=http://localhost:5090 dotnet run --project Frontend/LabLend2.Web --urls http://localhost:5081
```

Der Host ist ein einfacher Proxy für GET, POST, PUT und DELETE. Er ist nicht als öffentlicher Reverse Proxy mit Authentifizierung oder Zugriffskontrolle gedacht. Das gesamte Projekt ist eine lokale Schulübung, keine produktionsreife öffentliche Anwendung.

### Frontend prüfen

1. Backend und Frontend wie oben starten; Übersicht muss Bestandszahlen und die überfällige Seed-Ausleihe anzeigen.
2. Gerät und Kategorie anlegen, Gerät filtern, bearbeiten und löschen; bei Löschkonflikten muss die Fehlermeldung erscheinen.
3. Zwei verfügbare Geräte an Schüler 2 ausgeben, Ausleihe öffnen und eine Position als defekt zurückgeben. Reparatur anschließend über Geräte buchen.
4. Eine zukünftige Reservierung anlegen und eine Überschneidung versuchen; die API muss den Konflikt anzeigen.
5. Statistik mit aktuellem Datum und einem leeren Zeitraum abrufen. Ergebnisse mit `/api/statistics/loans` vergleichen.
6. Bei ausgeschaltetem Backend muss eine verständliche 502-Fehlermeldung erscheinen. Mobilansicht und Tastaturbedienung prüfen.

Die Frontend-Implementierung ist als Quellcode vorhanden; ein .NET-Build und ein End-to-End-Test mit SQL Server wurden in der Erstellungsumgebung nicht durchgeführt.
