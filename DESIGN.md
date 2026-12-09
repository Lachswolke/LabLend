# LabLend 2.0 – Datenmodell und Entwurfsentscheidungen

**Status:** Entwurf, Freigabe durch die Lehrkraft ausständig.

Grundlage sind der Arbeitsauftrag (A1–A10) und das vom Schüler bereitgestellte ER-Diagramm. Die folgenden fachlichen Annahmen konkretisieren offene Anforderungen; sie sind keine zusätzlichen Vorgaben der Lehrkraft. A1–A8 haben Vorrang. A9 ist im Modell bereits vorgesehen, A10 kann aus den Ausleihdaten berechnet werden. Die Umsetzung der Kür ist optional.

## 1. ER-Diagramm

Die neun Entitäten und ihre Schlüssel entsprechen der bereitgestellten Vorlage. Die unteren Zeilen des Bildes sind teilweise abgeschnitten; `Remark` und `Purpose` werden entsprechend den erkennbaren Angaben als optionale Texte mit maximal 200 Zeichen ausgelegt.

```mermaid
erDiagram
    Person ||--o| Student : ist
    Person ||--o| Staff : ist
    Staff ||--o| Teacher : ist
    Student ||--o{ Loan : leiht
    Staff ||--o{ Loan : gibt_aus
    Category ||--o{ Device : hat
    Loan ||--|{ LoanItem : enthaelt
    Device ||--o{ LoanItem : wird_verliehen_in
    Device ||--o{ Reservation : ist_reserviert_in
    Teacher ||--o{ Reservation : reserviert

    Person {
        int Id PK
        string FirstName "max 50"
        string LastName "max 50"
    }
    Student {
        int Id PK
        int PersonId FK, UK
        string SchoolClass "max 10"
        string Email UK "max 100"
    }
    Staff {
        int Id PK
        int PersonId FK, UK
        string Shortcode UK "max 10"
    }
    Teacher {
        int Id PK
        int StaffId FK, UK
    }
    Category {
        int Id PK
        string Name UK "max 50"
        int MaxLoanDays "groesser 0"
    }
    Device {
        int Id PK
        string InventoryNumber UK "max 20"
        string Name "max 100"
        date PurchaseDate
        int CategoryId FK
        bool IsDefective
    }
    Loan {
        int Id PK
        int StudentId FK
        int StaffId FK
        datetime LoanedAt
    }
    LoanItem {
        int LoanId PK, FK
        int DeviceId PK, FK
        date DueDate
        datetime ReturnedAt "nullable"
        string ReturnCondition "enum, max 20, nullable"
        string Remark "max 200, nullable"
    }
    Reservation {
        int Id PK
        int TeacherId FK
        int DeviceId FK
        date StartDate
        date EndDate "mindestens StartDate"
        string Purpose "max 200, nullable"
    }
```

## 2. Entitäten und Attribute

| Entität | Zweck | Besonderheiten |
| --- | --- | --- |
| `Person` | Gemeinsame Stammdaten | Vor- und Nachname sind Pflichtfelder, je maximal 50 Zeichen. |
| `Student` | Ausleihberechtigte Person | Eindeutige `PersonId` und `Email`; aktuelle Klasse und Kontaktadresse. |
| `Staff` | Personalstammdaten | Eindeutige `PersonId` und eindeutiges Kürzel (`Shortcode`). |
| `Teacher` | Zusatzrolle für Reservierungen | Genau ein Staff-Datensatz; `StaffId` eindeutig. |
| `Category` | Gerätekategorie mit Ausleihregel | Eindeutiger Name; `MaxLoanDays > 0`. |
| `Device` | Physisches, einzeln inventarisiertes Gerät | Eindeutige Inventarnummer, genau eine Kategorie, aktueller Defektstatus. |
| `Loan` | Kopf eines Ausgabevorgangs | Genau ein Schüler, ein ausgebender Mitarbeiter und ein Ausgabezeitpunkt. |
| `LoanItem` | Einzelnes Gerät innerhalb eines Vorgangs | Zusammengesetzter PK (`LoanId`, `DeviceId`); Fälligkeit und Rückgabe pro Gerät. |
| `Reservation` | Geplante Reservierung eines Geräts (A9, Kür) | Genau ein Teacher und Device; Zeitraum einschließlich beider Grenzen. |

## 3. Beziehungen und Löschverhalten

| Beziehung (Principal → Dependent) | Kardinalität | Löschverhalten | Begründung |
| --- | --- | --- | --- |
| Person → Student | 1 : 0..1 | Restrict | Person mit Schülerrolle nicht versehentlich entfernen. |
| Person → Staff | 1 : 0..1 | Restrict | Person mit Personalrolle erhalten. |
| Staff → Teacher | 1 : 0..1 | Restrict | Reservierungsberechtigte Rolle nicht implizit entfernen. |
| Student → Loan | 1 : 0..n | Restrict | Ausleihhistorie und Zuordnung erhalten. |
| Staff → Loan | 1 : 0..n | Restrict | Ausgebendes Personal nachvollziehbar halten. |
| Category → Device | 1 : 0..n | Restrict | Geräte müssen immer einer Kategorie zugeordnet sein. |
| Loan → LoanItem | 1 : 1..n | Restrict | Keine versehentliche Löschung der Rückgabehistorie. |
| Device → LoanItem | 1 : 0..n | Restrict | Inventar- und Ausleihhistorie erhalten. |
| Teacher → Reservation | 1 : 0..n | Restrict | Reservierungen behalten ihre Zuordnung. |
| Device → Reservation | 1 : 0..n | Restrict | Keine verwaisten Reservierungen. |

Alle Fremdschlüssel sind Pflichtfelder. `Loan → LoanItem` muss fachlich mindestens einen Eintrag haben; ein Fremdschlüssel allein erzwingt diese Mindestanzahl nicht. Die Anwendung erstellt den Kopf nur gemeinsam mit mindestens einem Eintrag in einer Transaktion. `Restrict` wird für SQL Server als nicht kaskadierendes Löschverhalten umgesetzt.

## 4. Fachliche Annahmen und verbindliche Implementierungsregeln des Entwurfs

### 4.1 Personen und Berechtigungen

- Eine Person kann eine Schüler- und/oder Personalrolle haben. Pro Person ist höchstens ein Datensatz je Rolle erlaubt. Die Rollen schließen einander im vorgegebenen Modell nicht aus.
- Ein Teacher ist immer zugleich Staff; `Staff` wird daher als allgemeiner Personalstamm verstanden, nicht ausschließlich als Werkstättenpersonal. Der Arbeitsauftrag unterscheidet diese Gruppen, das Diagramm enthält aber keine eigene Werkstättenrolle. Für die Schulübung gelten alle vorhandenen Staff-Datensätze als zur Ausgabe berechtigt. Falls dies nicht zutrifft, ist vor Umsetzung ein Berechtigungsattribut oder eine weitere Rolle zu vereinbaren.
- Ein Loan hat genau einen Student und einen Staff als Verantwortliche; Gruppenausleihen werden dem tatsächlich verantwortlichen Schüler zugeordnet.
- Schüler, Personal und Lehrkräfte werden zunächst mit Seed-Daten bereitgestellt. CRUD-Endpunkte für diese Stammdaten sowie Login, Rollenprüfung per Token und Benachrichtigungen sind nicht Teil der Pflicht-API. `StaffId` wird im Request angegeben und auf Existenz geprüft; das ist keine echte Authentifizierung und genügt nur für den Übungsbetrieb.
- Klasse und E-Mail sind aktuelle Stammdaten. Historische Klassenstände werden nicht gesondert gespeichert; die Überfälligkeitsliste zeigt die derzeit eingetragene Klasse.

### 4.2 Geräte und Kategorien (A1, A2)

- Ein Device steht für genau ein physisches Gerät, nicht für einen Gerätetyp oder eine Menge. Mehrere identische Notebooks erhalten unterschiedliche Inventarnummern.
- Inventarnummer, Kategoriebezeichnung, E-Mail und Personalkürzel werden ohne führende oder nachfolgende Leerzeichen gespeichert und ohne Beachtung der Groß-/Kleinschreibung eindeutig gehalten. Inventarnummer und Kürzel werden auf Großschreibung normalisiert, E-Mail auf Kleinschreibung; für Kategorienamen bleibt die Schreibweise erhalten und die DB-Eindeutigkeit muss case-insensitive sein.
- Namen dürfen sich bei Personen und Geräten wiederholen. Pflichttexte dürfen nicht leer sein. Maximallängen entsprechen dem ER-Diagramm. E-Mails werden syntaktisch geprüft, nicht auf tatsächliche Erreichbarkeit.
- `PurchaseDate` darf nicht in der Zukunft liegen. Neue Geräte sind standardmäßig nicht defekt; spätere Korrekturen am Anschaffungsdatum und Namen sind erlaubt. `IsDefective` wird nach der Anlage nur über die Rückgabe- bzw. Reparaturlogik geändert, nicht über ein allgemeines Update-DTO.
- Kategorien dürfen unterschiedliche maximale Ausleihdauern haben. `MaxLoanDays` ist eine positive ganze Zahl; eine Änderung gilt nur für neue Ausleihen. Die bereits gespeicherten `DueDate`-Werte werden nicht rückwirkend verändert.
- Eine Kategorieänderung eines Geräts ist nur ohne offene Ausleihe zulässig. Eine Inventarnummer darf nach der ersten Ausleihe oder Reservierung nicht mehr geändert werden, damit die Historie nachvollziehbar bleibt.
- Physisch löschen darf man ein Gerät nur, wenn weder Ausleih- noch Reservierungsdaten darauf verweisen. Andernfalls liefert die API `409 Conflict`. Ein separates Archivierungsfeld ist im Modell nicht vorgesehen.

### 4.3 Zeitmodell und Fälligkeit (A2, A7)

- `LoanedAt` und `ReturnedAt` sind serverseitig erzeugte UTC-Zeitpunkte (C# `DateTime`, SQL Server `datetime2`, UTC-Konvention auch beim Lesen). Clients können sie nicht frei setzen. `PurchaseDate`, `DueDate`, `StartDate`, `EndDate` sind reine Kalendertage (`DateOnly`, SQL `date`).
- Als fachliche Zeitzone gilt `Europe/Vienna` (Schulstandort). Die Anwendung nutzt eine zentrale Uhr, damit Datumsregeln reproduzierbar getestet werden können. Ausgabe- und Rückgabedatum werden bei Bedarf aus UTC in diese Zeitzone umgerechnet.
- Tage sind Kalendertage, keine Unterrichtstage. Wochenenden und Ferien werden mitgezählt. Eine Ausleihe am 9. Dezember mit maximal sieben Tagen darf bis einschließlich 16. Dezember laufen; ab 17. Dezember ist sie überfällig.
- Die Fälligkeit wird für jedes `LoanItem` separat festgelegt. Standard: Ausgabedatum + `Category.MaxLoanDays`. Optional darf der Request ein früheres Fälligkeitsdatum je Gerät angeben; es muss mindestens dem lokalen Ausgabedatum und höchstens dem errechneten Maximum entsprechen. Eine Überschreitung führt zu `409 Conflict`, ein Datum vor der Ausgabe zu `400 Bad Request`.
- Die Fälligkeit wird bei der Ausgabe dauerhaft gespeichert und nicht aus der aktuellen Kategorie neu berechnet. Verlängerungen, rückdatierte Ausleihen und nachträgliche Fälligkeitsänderungen sind nicht vorgesehen.

### 4.4 Ausgabe mehrerer Geräte (A4, A6, A8)

- Ein Ausleihvorgang muss mindestens ein Gerät enthalten. Dasselbe Gerät darf im Request nicht mehrfach vorkommen (`400`).
- Ein Schüler kann gleichzeitig mehrere offene Ausleihen besitzen. Es gibt keine feste Obergrenze an Geräten oder Ausleihen, solange keine Regel verletzt wird.
- Im Pflichtumfang ist ein Gerät aktuell verfügbar, wenn es nicht defekt ist und kein `LoanItem` dieses Geräts mit `ReturnedAt == null` existiert. Mit A9 schließen zusätzlich heute aktive Reservierungen die aktuelle Verfügbarkeit aus; zukünftige Reservierungen werden bei der Prüfung des geplanten Ausleihzeitraums berücksichtigt (Abschnitt 4.8).
- Die API prüft Schüler und Personal, alle Geräte, individuelle Fälligkeiten, aktuelle Verfügbarkeit und die Überfälligkeit des Schülers. Unbekannte IDs führen zu `404`, ungültige Daten zu `400`, fachliche Konflikte zu `409`.
- Sobald ein Gerät nicht verfügbar ist oder der Schüler ein überfälliges Gerät hat, wird die gesamte Ausgabe abgelehnt. Keine Teilausgabe, kein leerer Loan, kein teilweise gespeicherter Request.
- Prüfung und Speicherung erfolgen in einer Transaktion. Parallel laufende Ausgaben dürfen nicht dasselbe Gerät erfolgreich ausgeben; die technische Absicherung steht in Abschnitt 6.

### 4.5 Einzelrückgabe und Zustand (A5)

- Zurückgegeben wird ein bestimmtes Gerät eines bestimmten Loans, eindeutig durch `LoanId` und `DeviceId`. Andere Geräte desselben Loans bleiben offen.
- Eine Rückgabe benötigt zwingend einen gültigen `ReturnCondition`-Wert. Festgelegte C#-Enum-Werte: `Good` (in Ordnung), `Damaged` (beschädigt), `Defective` (defekt). Speicherung als String mit maximal 20 Zeichen; numerische Enum-Eingaben und unbekannte Werte werden abgelehnt.
- `Remark` ist optional, maximal 200 Zeichen, beispielsweise zur Beschreibung einer Beschädigung. Leere oder reine Leerzeicheneingaben werden zu `null` normalisiert. Der Arbeitsauftrag verlangt keine Pflichtbemerkung bei Beschädigungen.
- Bei Ausgabe sind `ReturnedAt`, `ReturnCondition` und `Remark` null. Erst die Rückgabe setzt den Zeitpunkt und den Zustand; sie darf nicht vor der Ausgabe liegen.
- `Good` und `Damaged` bedeuten im Entwurf weiterhin verleihbar, sofern das Gerät nicht anderweitig defekt ist. `Damaged` steht nur für nicht funktionsbeeinträchtigende Schäden. Ein funktionsbeeinträchtigender oder sicherheitsrelevanter Schaden muss als `Defective` erfasst werden.
- Bei `Defective` wird `Device.IsDefective` in derselben Transaktion auf true gesetzt. Ein nicht defekter Rückgabezustand setzt einen bereits bestehenden Defekt nicht automatisch zurück.
- Eine doppelte Rückgabe führt zu `409`; ein nicht vorhandener LoanItem zu `404`. Bereits gebuchte Rückgaben werden nicht überschrieben.
- Ein Loan gilt als abgeschlossen, wenn alle zugehörigen LoanItems zurückgegeben wurden. Der Abschluss wird berechnet; kein zusätzliches Statusfeld am Loan.

### 4.6 Defekte und Reparatur (A6)

- `Device.IsDefective` ist der aktuelle technische Zustand. `LoanItem.ReturnCondition` beschreibt dagegen den historischen Zustand zum Rückgabezeitpunkt. Eine Reparatur verändert keine vergangenen Rückgabedaten.
- Der Reparatur-Endpunkt ist nur für ein vorhandenes, defektes Gerät ohne offene Ausleihe zulässig. Er setzt `IsDefective` auf false. Bei nicht defekten oder noch ausgeliehenen Geräten folgt `409`, bei unbekannten Geräten `404`.
- Reparaturen werden nicht als eigene Entität protokolliert. Reparaturdatum, Kosten, Techniker und Wartungshistorie sind außerhalb des vorgegebenen Modells.
- Ein Defekt wird regulär über die Rückgabe gemeldet; für bereits defekt inventarisierte Geräte darf der initiale Defektstatus explizit gesetzt werden. Eine separate Defektmeldung außerhalb einer Rückgabe wäre eine optionale Erweiterung, keine Pflichtfunktion.

### 4.7 Überfälligkeit und Ausleihsperre (A7, A8)

- Ein LoanItem ist genau dann überfällig, wenn `ReturnedAt == null` und `DueDate < heute` (heute in der Schulzeitzone). Ein heute fälliges Gerät ist noch nicht überfällig.
- Die Liste enthält je überfälligem Gerät mindestens Geräte-ID, Inventarnummer, Bezeichnung, Schüler-ID, Vor- und Nachname, Klasse, E-Mail, Loan-ID und Fälligkeit. Sortierung: älteste Fälligkeit zuerst, dann Loan-ID und Geräte-ID.
- Ein einziger offener überfälliger LoanItem sperrt sämtliche neuen Ausleihen des betroffenen Schülers. Andere Schüler bleiben unberührt. Es gibt keine manuelle Ausnahme und keine Kulanzfrist.
- Die Sperre wird bei jeder Ausgabe live berechnet und entfällt automatisch, sobald alle überfälligen Geräte zurückgegeben sind. Ein pünktlich noch offenes Gerät verhindert keine Ausgabe. Eine verspätete, aber abgeschlossene Rückgabe führt zu keiner weiteren Sperre.
- Rückgaben sind auch bei aktiver Ausleihsperre erlaubt. Gebühren, Mahnungen und Sperrfristen nach der Rückgabe sind nicht vorgesehen.

### 4.8 Reservierungen (A9, optionale Kür)

- Reservierungen gelten für genau ein Gerät und einen Teacher. Gruppenreservierungen, Serienreservierungen und automatische Umwandlung in einen Loan sind nicht vorgesehen. Lehrkräfte können in der Pflicht-API nicht selbst als Student ausleihen, außer sie besitzen tatsächlich zusätzlich eine Student-Rolle.
- Ein Zeitraum umfasst Start- und Enddatum einschließlich. `StartDate` muss nach dem aktuellen lokalen Kalendertag liegen; `EndDate >= StartDate`. Eine eintägige Reservierung ist möglich. `Purpose` ist optional (maximal 200 Zeichen).
- Überschneidung desselben Geräts liegt vor, wenn `existing.StartDate <= new.EndDate && new.StartDate <= existing.EndDate`. Zwei Reservierungen am selben Kalendertag überschneiden sich; direkt aufeinanderfolgende Tage sind erlaubt. Reservierungen unterschiedlicher Geräte sind unabhängig.
- Defekte Geräte dürfen nicht neu reserviert werden. Ein aktuell verliehenes Gerät darf für später reserviert werden, wenn seine Fälligkeit vor dem Reservierungsbeginn liegt. Es besteht keine Garantie, dass es tatsächlich rechtzeitig zurückgegeben wird. Der Reservierungszeitraum ist unabhängig von der maximalen Schüler-Ausleihdauer.
- Mit A9 darf eine neue Ausleihe nicht in einen bestehenden Reservierungszeitraum hineinreichen, auch nicht an dessen Starttag. Ein heute reserviertes Gerät ist nicht für reguläre Schülerausleihen verfügbar; eine zukünftige Reservierung wird erst bei der Zeitraumsprüfung relevant.
- Da im Modell kein Statusfeld existiert, gelten abgelaufene Reservierungen als historisch; zukünftige Reservierungen können bei Bedarf durch einen eigenen optionalen DELETE-Endpunkt storniert werden. Historische Reservierungen bleiben erhalten. Keine automatischen Sanktionen bei verspäteter Rückgabe.
- Zeitraumsprüfung und Speicherung müssen gegen gleichzeitige Reservierungen und Ausgaben für dasselbe Gerät abgesichert werden. Die Pflichtfunktionen können unabhängig von A9 umgesetzt werden.

### 4.9 Statistik (A10, optionale Kür)

- Eine Ausleihe wird pro `LoanItem` als ein Ausleihereignis gezählt, unabhängig von Dauer oder Rückgabestatus. Eine Ausgabe von drei Geräten zählt als drei Geräteausleihen.
- Auswertung nach `Loan.LoanedAt` in der Schulzeitzone; das Schuljahr wird als expliziter Datumsbereich übergeben. Rangfolge: Anzahl absteigend, bei Gleichstand ID aufsteigend.
- Geräte werden über ihre ID, Kategorien über die aktuell zugewiesene Kategorie gruppiert. Nachträgliche Kategorieänderungen können historische Kategorieauswertungen beeinflussen. Eine historische Kategoriezuordnung ist im vorgegebenen Modell nicht enthalten.
- SQL Server materialisiert den Cube pro UTC-Ausleihzeitpunkt; die Trigger aktualisieren betroffene Zeitpunkte, der DAL filtert und summiert die gespeicherten Werte serverseitig pro Cube-Ebene. Die Ebenen sind alternative Summen und dürfen nicht addiert werden. Der Gesamtwert beträgt bei leerem Zeitraum 0. Der Clustered Index der Cube-Tabelle unterstützt den Zeitfilter. Keine zusätzliche OLAP-Infrastruktur.

### 4.10 API-Verhalten und Umfang

- REST-Controller nutzen DTOs (C# `record`), nicht EF-Entitäten als öffentliches Request-/Response-Format. Schreib-DTOs erlauben nur die jeweils zulässigen Felder; IDs, Zeitstempel und berechnete Statuswerte werden serverseitig verwaltet.
- Gerätefilter `categoryId` und `available` sind optional und werden gemeinsam mit AND angewandt. `available=false` liefert aktuell nicht verfügbare Geräte. Ohne Filter werden alle Geräte gelistet; leere Ergebnisse liefern `200` mit leerer Liste. Bei gültiger, aber nicht vorhandener Kategorie-ID als Filter ist das Ergebnis leer.
- Listen verwenden stabile Sortierungen (standardmäßig ID aufsteigend). Lesezugriffe erfolgen asynchron und ohne Tracking; Beziehungen werden für DTOs gezielt projiziert.
- Erfolgreiche Erstellung liefert `201 Created` mit Location auf eine vorhandene Ressourcenroute. Leseoperationen liefern `200`, erfolgreiche Updates, Rückgaben, Reparaturen und Löschungen können einheitlich `204 No Content` liefern. Die konkrete Routentabelle wird vor Phase 3 in README.md festgelegt; für erstellte Ressourcen sind passende GET-Routen vorzusehen.
- Fehlerantworten sind `ProblemDetails` bzw. `ValidationProblemDetails`: `400` für fehlerhafte Eingaben, `404` für nicht vorhandene angesprochene Ressourcen oder referenzierte IDs bei Schreiboperationen, `409` für Konflikte mit fachlichen Regeln, Eindeutigkeit oder bestehenden Referenzen. Interne DB-Fehler dürfen keine Verbindungsdaten oder Stacktraces offenlegen.
- SQL Server, EF Core Code-First, Fluent API, Migrationen, `AddOpenApi`, Swagger UI und Scalar werden laut Arbeitsauftrag verwendet. Zugangsdaten gehören nicht ins Git-Repo; Verbindung über lokale User Secrets oder Umgebungsvariable `ConnectionStrings__LabLend`. Datenbankname für dieses Projekt: `LabLend2_Seiler` (Annahme: Einzelabgabe unter diesem Nachnamen).
- Kein Frontend, keine E-Mail-Zustellung, kein Login, kein automatisierter Mahnservice und kein Reparaturmanagement im Pflichtumfang. OpenAPI, Swagger UI, Scalar und HTTP-Testdatei dienen zur Demonstration der API.

## 5. Verworfene Alternativen

| Alternative | Entscheidung und Begründung |
| --- | --- |
| Rückgabedatum und Zustand direkt am Loan | Verworfen: Geräte eines Vorgangs werden zu unterschiedlichen Zeitpunkten zurückgegeben (A5). Stattdessen auf LoanItem. |
| Automatische EF-n:m-Beziehung ohne eigene Entität | Verworfen: DueDate, ReturnedAt, ReturnCondition und Remark sind Attribute der konkreten Ausleihe eines Geräts. Expliziter LoanItem. |
| Separates Feld IsLoaned oder Availability am Device | Verworfen: Ausleihstatus ist aus offenen LoanItems ableitbar. Redundanz könnte widersprüchliche Zustände erzeugen. IsDefective bleibt als unabhängige fachliche Information erhalten. |
| Fälligkeit bei jeder Abfrage aus aktueller Kategorie berechnen | Verworfen: Eine Änderung der maximalen Dauer würde vergangene Vereinbarungen rückwirkend verändern. DueDate ist ein historischer Vertragswert. |
| Defektstatus ausschließlich aus letzter Rückgabe ableiten | Verworfen: Eine zwischenzeitliche Reparatur kann den aktuellen Status ändern, ohne historische Rückgaben zu verändern. |
| Physisches Löschen von Geräten mitsamt Ausleihdaten | Verworfen: Historie und Verantwortlichkeit müssen erhalten bleiben. Restrict statt Cascade. |
| Ein einzelnes Rollen-Enum auf Person | Nicht gewählt, weil das bereitgestellte Modell eigenständige Student-, Staff- und Teacher-Datensätze mit jeweils eigenen Attributen vorsieht. Mehrfachrollen sind möglich. |

Der KI-Beitrag konkretisiert die Regeln und Constraints, ersetzt aber nicht das bereitgestellte Datenmodell. Es wurden keine zusätzlichen Entitäten oder Attribute eingeführt. Die Semantik von Rollen, Daten, Löschung und optionalen Reservierungen muss bei der Modellfreigabe bestätigt werden.

## 6. Technische Absicherung der Geschäftsregeln

### Datenbank (EF Core Fluent API)

- Primärschlüssel: alle `Id`-Felder als generierte Integer, ausgenommen LoanItem mit zusammengesetztem PK (`LoanId`, `DeviceId`).
- Unique-Indizes auf `Student.PersonId`, `Student.Email`, `Staff.PersonId`, `Staff.Shortcode`, `Teacher.StaffId`, `Category.Name`, `Device.InventoryNumber`. Eindeutigkeit der relevanten Texte ohne Beachtung der Groß-/Kleinschreibung (geeignete SQL-Server-Collation und Normalisierung).
- Gefilterter Unique-Index auf `LoanItem.DeviceId` mit Filter `[ReturnedAt] IS NULL`: maximal eine offene Ausleihe pro physischem Gerät, auch bei parallelen Requests.
- Check-Constraints für `Category.MaxLoanDays > 0`, `Reservation.EndDate >= Reservation.StartDate`, zulässige `ReturnCondition`-Strings und konsistente Rückgabefelder: entweder alle drei Rückgabefelder null, oder ReturnedAt und ReturnCondition beide gesetzt (Remark optional).
- Pflichtfelder, Spaltenlängen, Fremdschlüssel und Restrict-Verhalten werden per Fluent API konfiguriert. `ReturnCondition` ist ein nullable Enum mit String-Konvertierung. Zeitstempel werden nach der vereinbarten UTC-Konvention verarbeitet.
- Indizes für häufige Abfragen prüfen: `Loan.StudentId`, `LoanItem` auf offene Fälligkeiten (z. B. `DueDate` mit Filter `ReturnedAt IS NULL`), `Reservation` auf (`DeviceId`, `StartDate`, `EndDate`). Der konkrete SQL-Server-Ausführungsplan kann später überprüft werden.

### Anwendung und Transaktionen

- Tabellenübergreifende Regeln (Fälligkeit im Vergleich zur Kategorie, Defektstatus, Rückgabezeitpunkt, Ausleihsperre) werden in einem zentralen fachlichen Service geprüft; normale Check-Constraints reichen dafür nicht aus.
- Ausgabe: explizite Transaktion mit geeigneter Isolation, z. B. `Serializable`; bei Bedarf gezielte Sperren auf Student und betroffene Device-Datensätze in aufsteigender ID-Reihenfolge. Alle konkurrierenden Operationen (Rückgabe, Reparatur, Kategorieänderung, Ausgabe, optional Reservierung) müssen kompatible Sperrregeln verwenden. Die Sperr- und Wiederholungsstrategie ist in der Implementierung zu testen.
- Rückgabe und Defektstatusänderung bilden eine atomare Operation. Parallele Rückgaben müssen über Transaktion/Sperre oder ein bedingtes Update (`ReturnedAt IS NULL`) so behandelt werden, dass genau eine erfolgreich ist. A9 benötigt eine atomare Überschneidungsprüfung samt Schreibvorgang.
- Der gefilterte Unique-Index ist die zusätzliche DB-Verteidigung für A6. Erwartete Eindeutigkeits- und Nebenläufigkeitskonflikte werden gezielt in `409` übersetzt; vorübergehende Deadlocks werden begrenzt wiederholt (ganze Transaktion). Unerwartete Datenbankfehler bleiben Serverfehler.
- Keine separate Speicherung von `IsOverdue`, `IsAvailable`, `IsBlocked` oder Loan-Abschlussstatus: diese Werte werden aus den zugrunde liegenden Daten berechnet.

## 7. Abdeckungstabelle

| Anforderung | Abdeckung im Modell und in der Anwendung |
| --- | --- |
| A1 | Device.InventoryNumber (unique), Name, PurchaseDate, CategoryId |
| A2 | Category.MaxLoanDays (positiv); LoanItem.DueDate; Prüfung beim Erstellen |
| A3 | Student → Person: Name, SchoolClass, Email |
| A4 | Loan.StudentId, Loan.StaffId, Loan.LoanedAt, mindestens ein LoanItem |
| A5 | LoanItem.ReturnedAt, ReturnCondition (Enum), Remark; Einzelrückgabe |
| A6 | Device.IsDefective, offene LoanItems, gefilterter Unique-Index, Reparatur-Endpunkt |
| A7 | Offene LoanItems mit DueDate vor heute; Join über Loan, Student, Person, Device |
| A8 | Prüfung aller offenen überfälligen LoanItems des Schülers vor jeder Ausgabe |
| A9 (Kür) | Reservation mit TeacherId, DeviceId, StartDate, EndDate; Überschneidungsprüfung |
| A10 (Kür) | Aggregation über LoanItem, Loan.LoanedAt, Device und Category |

## 8. Seed-Daten und Abnahmetests (Plan)

Seed-Daten verwenden synthetische Namen, feste IDs und feste Datumswerte (`HasData`). Für die Demo im Dezember 2026 sind historische Fälligkeiten geeignet; für spätere Termine muss die Demo-Datenbasis oder Testuhr bewusst angepasst werden. Keine echten Schülerdaten verwenden.

| Testfall | Erwartetes Ergebnis |
| --- | --- |
| Kategorie mit 7 und Kategorie mit 14 Tagen | Beide korrekt gespeichert; individuelle Fälligkeiten einer gemischten Ausgabe |
| Zweite identische Inventarnummer (auch andere Schreibweise) | 409 |
| Gültige Ausgabe mit zwei verfügbaren Geräten an nicht gesperrten Schüler | 201, ein Loan und zwei LoanItems |
| Leere Geräteliste oder doppelte Geräte-ID | 400, keine Speicherung |
| Unbekannter Schüler, Staff oder Device | 404, keine Speicherung |
| Fälligkeit über maximaler Kategoriedauer | 409, keine Speicherung |
| Ausgabe mit einem freien und einem ausgeliehenen oder defekten Gerät | 409, auch das freie Gerät bleibt unverliehen |
| Zwei parallele Ausgaben desselben freien Geräts | Genau eine erfolgreich; höchstens ein offener LoanItem |
| Einzelrückgabe aus einem Loan mit zwei Geräten | 204; nur das zurückgegebene Gerät ist frei (falls nicht defekt) |
| Wiederholte Rückgabe oder zwei parallele Rückgaben | 409 für die zweite Rückgabe; Historie unverändert |
| Ungültiger Rückgabezustand | 400 |
| Rückgabe als Defective, anschließende Ausgabe | Rückgabe 204; Ausgabe 409 |
| Reparatur eines defekten, nicht ausgeliehenen Geräts | 204; Gerät wieder verfügbar, Rückgabehistorie unverändert |
| Gerät mit Fälligkeit gestern, heute und morgen, jeweils offen | Nur gestern in Überfälligkeitsliste |
| Schüler mit mindestens einem überfälligen Gerät | Neue Ausgabe 409, Rückgabe möglich |
| Letztes überfälliges Gerät zurückgeben | Neue Ausgabe wieder möglich |
| Löschen eines Geräts mit Ausleihhistorie | 409 |
| Optional: sich überschneidende Reservierungen desselben Geräts | 409; bei verschiedenen Geräten erlaubt |
| Optional: Ausleihe endet am Starttag einer Reservierung | 409 |

## 9. Freigabe durch die Lehrkraft

**Ausständig.** Besonders zu bestätigen sind die Annahmen zu Personalberechtigungen (Teacher als Staff), beschädigten Geräten, Fristen, Löschung und dem optionalen Reservierungsumfang. Erst nach Freigabe wird das EF-Core-Modell umgesetzt.

## 10. Änderungen nach Freigabe

Noch keine. Änderungen an Entitäten, Beziehungen oder fachlichen Regeln nach der Freigabe werden hier mit Datum, Begründung und Auswirkung auf Migrationen/API dokumentiert.

## 11. Implementierungsstand – EF Core und SQL-Objekte (Entwurf)

Die Implementierung übernimmt die neun Entitäten ohne neue fachliche Tabellen. Keyless Read Models repräsentieren SQL-Views, keine zusätzlichen Entitäten im relationalen Datenmodell. A9 und A10 sind inzwischen als API-Endpunkte und Datenzugriff implementiert. Die Reservierungsregeln werden außerdem in SQL abgesichert.

- `vw_DeviceAvailability`, `vw_OverdueDevice`, `vw_BlockedStudent` berechnen die Statuswerte bei jeder Abfrage. Die SQL-Server-Schulzeit wird aus UTC mit `AT TIME ZONE 'W. Europe Standard Time'` ermittelt. Es gibt keine redundanten Statusfelder.
- `TR_LoanItems_Rules` prüft A2, A5, A6 und A8 auch bei direkten SQL-Schreiboperationen; bei einer defekten Rückgabe aktualisiert er den aktuellen Gerätezustand. Ein gefilterter Unique-Index verhindert doppelte offene Ausleihen. Der Trigger schützt bestehende Ausleihpositionen vor Änderung außer der einmaligen Rückgabe. `TR_Devices_Rules` schützt Geräte mit Historie; `TR_Loans_Immutable` schützt Ausleihköpfe.
- SQL-Views, Cube-Tabelle, Refresh-Prozedur und Trigger werden in die erste Code-First-Migration nach dem Seed eingefügt, weil die historischen Seed-Daten die Regeln für *neue* Ausleihen absichtlich nicht erfüllen. Der Down-Pfad entfernt erst die SQL-Objekte. Die Migrationsdateien werden beim ersten Setup per EF erzeugt; kein SDK zur Erzeugung in der Erstellungsumgebung vorhanden.
- Für die vom Service gesteuerten Operationen wird Serializable verwendet. Eine direkte SQL-Transaktion könnte dennoch einen leeren Loan anlegen: die Kardinalität 1..n ist nicht per FK erzwingbar. Die API stellt sie atomar sicher. SQL-Administratoren können bewusst Daten administrieren; keine direkte Schreibberechtigung für API-Clients. Direkte SQL-Änderungen an Stammdaten sind nicht vollständig auf die Service-Normalisierung begrenzt.
- SQL-Deadlocks und Unique-/FK-Konflikte werden als HTTP 409 behandelt. Entgegen dem ursprünglichen Entwurf wird noch kein automatischer Deadlock-Retry durchgeführt; Wiederholung ist Sache des Clients. Die Nebenläufigkeit ist auf dem SQL Server praktisch zu prüfen.
- Die BLL nutzt den injizierten `TimeProvider`, der SQL Server weiterhin seine eigene UTC-Uhr. Beide Systeme müssen zeitlich synchron sein. Historische Seed-Werte sind fix, die Überfälligkeit ist live berechnet.
- Die Lehrkraftfreigabe wurde nicht nachgewiesen; Implementierung auf Grundlage des expliziten Folgeauftrags als Entwurf. Keine Live-Tests durchgeführt. Die Testdateien beschreiben erwartete, nicht bestätigte Ergebnisse.

## Schichtenarchitektur und Codegenerierung

- DAL (`Backend/LabLend2.DAL`): Entitäten, Fluent API, Seed, SQL-Views, Trigger, Migrationen, LINQ-Abfragen und Transaktionsmechanik.
- BLL (`Backend/LabLend2.BLL`): Geschäftsregeln A2, A5, A6, A8, DTOs und fachliche Fehler. Verwendet fachliche DAL-Methoden über `ILabLendData` statt EF direkt.
- API (`Backend/LabLend2.Api`): HTTP-Routen, Request-Validierung durch ASP.NET Core, DI und ProblemDetails. Die DAL wird hier nur zur Konfiguration und für den providerunabhängigen Fehlervertrag referenziert.
- Frontend: eigene `Frontend/Frontend.slnx`, vorerst statischer Platzhalter ohne festgelegte UI-Technologie.
- Ponytail: vorhandenen Code wiederverwenden, keine zusätzlichen Abstraktionsschichten ohne konkreten Nutzen. EF Core übernimmt Tracking, Unit of Work und SQL-Generierung.
- Code-First bleibt verbindlich. Die lokale EF-CLI erzeugt Migrationen und Snapshot; SQL-Views, Cube-Tabelle, Refresh-Prozedur und Trigger werden ergänzt. Kein SDK verfügbar, daher keine ausgeführte Codegenerierung oder Build-Verifikation in dieser Umgebung.
- Keine Änderung am ER-Modell: Es enthält neun Entitäten inklusive Teacher und Reservation; die zuvor genannte Anzahl acht war ein Zählfehler.

## Interfaces und Austauschbarkeit

- `DAL/Interfaces/ILabLendData.cs`: fachliche Methoden für Lesen, Schreiben, Speichern und Transaktionen. Keine DbSets, IQueryable oder EF-Core-Typen im Vertrag. `FindDevice` und `FindLoanItem` liefern änderbare Entitäten; Änderungen werden beim nächsten `SaveChanges` persistiert. Eine alternative Implementierung muss diese Semantik und die DB-Regeln inklusive Defektstatus nach einer Rückgabe einhalten.
- `BLL/Interfaces/ILabLendService.cs`: 17 fachliche Operationen mit bestehenden DTOs. Alle Controller verwenden nur dieses Interface.
- `LabLendData` implementiert den DAL-Vertrag mit EF Core und übersetzt die bisherigen SQL-Konflikte in `DataConflictException`. Die API ordnet diesen Fehler wie bisher HTTP 409 zu; die SQL-Fehlernummern bleiben im DAL.
- `LabLendService` implementiert den BLL-Vertrag und erhält `ILabLendData` sowie den eingebauten .NET-`TimeProvider` per Konstruktor. Beide fachlichen Interfaces sind als Scoped registriert. Der System-TimeProvider ist Singleton.
- Ponytail: nur Interfaces an Schichtgrenzen, kein generisches Repository, kein eigenes Uhr-Interface und keine vierte Contracts-Assembly. DAL-Modelle bleiben gemeinsam verwendete CLR-Typen. Ein Wechsel des SQL-Providers ist nicht automatisch möglich, da die SQL-Objekte SQL-Server-spezifisch sind.
- Unverändert: ER-Modell, Views, Trigger, Migration-Setup, REST-Routen und getrennte Solutions. Interfaces aus vorhandenen öffentlichen Methodensignaturen abgeleitet; statischer Abgleich statt SDK-Build. Build und Datenbanktests ausständig.


## API-Erweiterung A9/A10 (09.12.2026)

- `TR_Reservations_Rules` prüft künftige Zeiträume, Defektstatus, Überschneidungen mit anderen Reservierungen und offenen Ausleihen. `TR_LoanItems_Rules` prüft zusätzlich Reservierungskonflikte. `vw_DeviceAvailability` schließt aktive Reservierungen aus.
- Beide Vorgänge laufen im DAL innerhalb Serializable-Transaktionen. SQL-Trigger verwenden Sperren auf betroffenen Devices und Zeitraumsabfragen; ein konkurrierender Deadlock ist als 409 abzubilden. Praktische Nebenläufigkeitstests stehen aus.
- A10 verwendet die View `dbo.vw_LoanCube` mit `GROUP BY LoanedAt, CUBE (CategoryId, DeviceId)` und `GROUPING_ID`. Der DAL filtert den UTC-Zeitraum und summiert je Gruppierungsschlüssel in SQL Server. Der DAL liest die SQL-seitig aggregierten und sortierten Ebenen 1 (Kategorie), 2 (Gerät) und 3 (Gesamtsumme) in einer Abfrage; Ebene 0 ist direkt in SQL verfügbar. Die BLL mappt nur. Das Zeitintervall wird aus lokalen Kalendertagen (inklusive) in UTC mit exklusiver oberer Grenze umgerechnet. Nur Geräte und Kategorien mit Ausleihereignissen werden ausgegeben, sortiert nach Anzahl absteigend und ID aufsteigend. Keine neue Tabelle oder redundante Statistikdaten.
- Reservierungsstorno ist gemäß Abschnitt 4.8 optional und nicht implementiert. Das ER-Modell und die separate Backend-/Frontend-Solution bleiben unverändert.
- 17 REST-Operationen, gemeinsame OpenAPI-Beschreibung für Swagger UI und Scalar, zentrale ProblemDetails, erweiterte .http-Datei und automatisierte HTTP-Prüfung. Kein Build, keine Migration und keine Live-Testausführung in dieser Umgebung.

## Repository-Bereinigung und Cube-Umstellung (09.12.2026)

- Keine Änderung am ER-Diagramm und keine Änderung bestehender API-Routen. Die Statistik-Antwort wurde additiv um `totalLoanCount` ergänzt.
- Separate Entitätsdateien, Fluent-API-Konfigurationen pro Entität und DTO-Dateien pro Fachbereich. Gemeinsame Projektparameter stehen in `Directory.Build.props`.
- SQL-Objekte liegen versioniert unter `Migrations/Sql/Initial/`; keine doppelte manuell gepflegte Schemavorschau. Die EF-CLI erzeugt weiterhin Migration und Snapshot. Keine automatische Änderung bereits migrierter Datenbanken.
- Zwei Interfaces bleiben erhalten, die redundanten Statistikmethoden wurden durch `GetLoanCube` ersetzt. Der DAL-Vertrag liefert bereits sortierte Cube-Ebenen, keine Rohdaten.
- Die bestehende Demo- und Teststrategie bleibt erhalten; zusätzliche Cube-Tests decken Gruppierungsebenen, leere Zeiträume und exakte Zeitgrenzen ab. SDK und SQL Server sind in der Erstellungsumgebung nicht verfügbar; daher nur statische Prüfungen.

## Cube als View

Die noch nicht generierte Initial-Migration installiert `vw_LoanCube` statt einer Table-Valued Function. Der exakte UTC-Zeitpunkt bleibt als fester Gruppierungsschlüssel erhalten, damit keine Zeitgrenze verloren geht. Nur gleichartige Cube-Ebenen werden summiert. Eine bereits angewendete Initial-Migration erfordert eine neue Upgrade-Migration; nicht rückwirkend verändern.


## Datenbankzentrierte Leseabfragen und Ausleihgraph

- `vw_OpenLoan` definiert offene Positionen zentral; der gefilterte Unique-Index garantiert höchstens eine offene Position je Gerät. `vw_OverdueDevice` und `vw_DeviceAvailability` verwenden diese Sicht.
- `vw_NextDeviceReservation` gruppiert nicht abgelaufene Reservierungen mit `MIN(StartDate)` nach Gerät. Die erweiterte `vw_DeviceAvailability` liefert diese Grenze zusammen mit `MaxLoanDays` und der offenen Fälligkeit. Keine redundant gespeicherten Zustände. Für einen Ausleihbeginn heute genügt der Vergleich des frühesten Reservierungsbeginns mit der gewünschten Fälligkeit. Bei einer Reservierung eines beliebigen zukünftigen Teilintervalls bleibt dagegen die vollständige parametrisierte Überschneidungsprüfung im DAL notwendig.
- `vw_StudentLoanStatus` kombiniert Schülerexistenz und Sperre. Nur die vier direkt gelesenen Views benötigen EF-Mapping; drei Basis-Views werden in SQL wiederverwendet.
- `Loan.Items` ist eine Navigation der bestehenden Fremdschlüsselbeziehung, keine Änderung des relationalen ER-Modells. EF übernimmt die Speicherung des Graphen mit einem SaveChanges-Aufruf; die Serializable-Transaktion und alle Trigger bleiben erhalten. Die Ausleihe wird mit einer Include-Abfrage gelesen, die API-DTOs ändern sich nicht.
- BLL validiert Eingaben und Zeiträume und mappt Antworten. Die Trigger behalten ihre expliziten Sperren und verbindlichen Prüfungen; keine Schreiblogik in Lese-Views. Vorabprüfungen reduzieren unnötige Schreibversuche, ersetzen aber keine Datenbankintegrität. Zeitabhängige Views und Trigger verwenden die SQL-Server-Uhr, der TimeProvider muss im Betrieb damit konsistent sein.
- Änderungen sind in der noch nicht generierten Initial-Migration enthalten. Bestehende Datenbanken brauchen eine eigene Upgrade-Migration. Kein Live-Build oder SQL-Test in der Erstellungsumgebung.

## Triggerbasierter materialisierter Cube

- Ersetzt die dynamische Cube-View durch die abgeleitete physische Tabelle `dbo.LoanCube` und eine reine Lese-View. Das fachliche ER-Modell bleibt gleich; die zusätzliche Aggregationstabelle ist eine bewusst redundante, wiederherstellbare technische Struktur.
- `RefreshLoanCube` nutzt weiterhin SQL `CUBE` und `GROUPING_ID`, berechnet jedoch ausschließlich betroffene UTC-Zeitpunkte neu. Eine transaktionsgebundene Anwendungssperre und Sperren auf Quellzeilen schützen konkurrierende Aktualisierungen; Deadlocks sind möglich und werden als Konflikt behandelt. Keine Hintergrundjobs.
- Neue LoanItems (auch Mehrzeilen-INSERT) und Kategorieänderungen eines Geräts aktualisieren die betroffenen Slices über die vorhandenen Regeltrigger. Rückgaben verändern die Ausleihanzahl nicht; Löschungen oder Umschreiben historischer LoanItems und Loans sind bereits verboten. Statistik verwendet weiterhin die aktuelle Gerätekategorie und aktuelle Namen, nicht historische Kategorien.
- Initiale Befüllung nach Seed; `DatabaseObjects.Down` entfernt abhängige Views, Trigger, Prozedur, Typ und Tabelle in korrekter Reihenfolge. Die Änderung gehört zur noch nicht generierten Initial-Migration; bestehende Datenbanken brauchen eine gesonderte Upgrade-Migration.
- Die API- und EF-Leseverträge bleiben unverändert. SQL-Tests prüfen die materialisierten Ergebnisse gegen eine unabhängige dynamische CUBE-Abfrage, einschließlich Mehrgeräteausleihe, Rückgabe, Kategorieänderung und Rollback. Live-Tests und Nebenläufigkeitstests stehen aus.
