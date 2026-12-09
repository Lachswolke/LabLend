# Frontend-Testplan

Voraussetzung: lokal gestartetes Backend und Frontend mit einer frisch migrierten Demo-Datenbank. Die folgenden Tests verändern Testdaten. Kein Testlauf gegen Produktionsdaten.

| Bereich | Test | Erwartung |
| --- | --- | --- |
| Übersicht | öffnen | Bestandszahlen, überfällige Geräte aus Seed |
| Geräte | Kategorie und Verfügbarkeit kombinieren, Suche | Filter und sichtbare Liste stimmen |
| Geräte | anlegen, Details, bearbeiten, löschen | 201/200/204, Tabelle aktualisiert |
| Geräte | Gerät mit Historie löschen | 409 im Dialog, Daten unverändert |
| Kategorien | anlegen, Details, Duplikat anlegen | 201, 200, 409 |
| Ausleihe | Schüler 2, Personal 1, zwei freie Geräte | 201, unterschiedliche Fälligkeiten möglich |
| Ausleihe | Schüler 1 (vor Seed-Rückgabe) | 409, kein Vorgang |
| Rückgabe | eine Position als Defective | 204, Position geschlossen, andere offen |
| Reparatur | defektes Gerät | 204, Gerät ohne offenen Konflikt wieder verfügbar |
| Reservierung | zukünftige Buchung, Details, Überschneidung | 201, 200, 409 |
| Statistik | Zeitraum und leerer Zeitraum | API-Gesamtzahl und Ranglisten, 0 bei leerem Zeitraum |
| Fehler | Backend abschalten | verständliche Fehlermeldung, Aktualisieren ermöglicht Wiederholung |
| Darstellung | schmaler Bildschirm, Tab-Navigation | Navigation und Tabellen bleiben bedienbar |

Status: Testplan, kein bestätigter Live-Test.
